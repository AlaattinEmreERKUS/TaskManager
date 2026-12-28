using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;

namespace TeamTasks.IntegrationTests;

[Collection(DatabaseCollection.Name)]
public class RateLimitTests(DatabaseFixture database)
{
    [Fact]
    public async Task Requests_over_the_limit_are_rejected_even_with_another_user_header()
    {
        await using var api = database.Api.WithWebHostBuilder(host => host.UseSetting("RateLimit:RequestsPerMinute", "3"));
        var client = api.CreateClient();

        var responses = new List<HttpResponseMessage>();
        for (var userId = 1; userId <= 4; userId++)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/tasks");
            request.Headers.Add("X-User-Id", userId.ToString());
            responses.Add(await client.SendAsync(request));
        }

        Assert.All(responses.Take(3), r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        var rejected = responses[3];
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.NotNull(rejected.Headers.RetryAfter);
        var problem = await rejected.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("rate_limit_exceeded", problem.GetProperty("code").GetString());
    }
}
