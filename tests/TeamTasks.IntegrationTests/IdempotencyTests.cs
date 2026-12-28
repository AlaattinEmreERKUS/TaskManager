using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TeamTasks.IntegrationTests;

[Collection(DatabaseCollection.Name)]
public class IdempotencyTests(DatabaseFixture database) : IAsyncLifetime
{
    public Task InitializeAsync() => database.DeleteAllTasksAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<HttpResponseMessage> PostAsync(string path, string? key, object body, int userId = 1)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("X-User-Id", userId.ToString());
        if (key is not null)
            request.Headers.Add("Idempotency-Key", key);
        return await database.Api.CreateClient().SendAsync(request);
    }

    private static object TaskBody(int assigneeId = 2, string title = "Tek görev") =>
        new { title, assigneeId, priority = "Low", dueDate = "2027-01-10" };

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response) =>
        await response.Content.ReadFromJsonAsync<JsonElement>();

    private async Task<int> CountTasksAsync()
    {
        var client = database.Api.CreateClient();
        client.DefaultRequestHeaders.Add("X-User-Id", "1");
        return (await client.GetFromJsonAsync<JsonElement>("/tasks")).GetProperty("totalCount").GetInt32();
    }

    [Fact]
    public async Task Repeated_request_returns_the_first_response_without_creating_again()
    {
        var first = await PostAsync("/tasks", "k1", TaskBody());
        var second = await PostAsync("/tasks", "k1", TaskBody());

        Assert.Equal(HttpStatusCode.Created, second.StatusCode);
        Assert.False(first.Headers.Contains("Idempotency-Replayed"));
        Assert.True(second.Headers.Contains("Idempotency-Replayed"));
        Assert.Equal(first.Headers.Location, second.Headers.Location);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
        Assert.Equal(1, await CountTasksAsync());
    }

    [Fact]
    public async Task Requests_with_the_same_key_at_the_same_time_create_one_task()
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => PostAsync("/tasks", "k1", TaskBody())));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Equal(1, await CountTasksAsync());
    }

    [Fact]
    public async Task Same_key_with_a_different_body_is_rejected()
    {
        await PostAsync("/tasks", "k1", TaskBody());

        var response = await PostAsync("/tasks", "k1", TaskBody(title: "Başka görev"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("idempotency_key_reused", (await ReadAsync(response)).GetProperty("code").GetString());
        Assert.Equal(1, await CountTasksAsync());
    }

    [Fact]
    public async Task Rejected_request_does_not_use_up_the_key()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await PostAsync("/tasks", "k1", TaskBody(assigneeId: 99))).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await PostAsync("/tasks", "k1", TaskBody())).StatusCode);
    }

    [Fact]
    public async Task Different_users_and_requests_without_a_key_are_independent()
    {
        await PostAsync("/tasks", "k1", TaskBody(), userId: 1);
        await PostAsync("/tasks", "k1", TaskBody(), userId: 2);
        await PostAsync("/tasks", null, TaskBody());
        await PostAsync("/tasks", null, TaskBody());

        Assert.Equal(4, await CountTasksAsync());
    }

    [Fact]
    public async Task Repeated_subtask_request_adds_one_subtask()
    {
        var location = (await PostAsync("/tasks", null, TaskBody())).Headers.Location!.ToString();

        await PostAsync($"{location}/subtasks", "k1", new { title = "Bir" });
        await PostAsync($"{location}/subtasks", "k1", new { title = "Bir" });

        var client = database.Api.CreateClient();
        client.DefaultRequestHeaders.Add("X-User-Id", "1");
        var task = await client.GetFromJsonAsync<JsonElement>(location);
        Assert.Equal(1, task.GetProperty("subTasks").GetArrayLength());
    }
}
