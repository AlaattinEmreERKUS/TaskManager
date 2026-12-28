using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TeamTasks.IntegrationTests;

[Collection(DatabaseCollection.Name)]
public class TasksApiTests(DatabaseFixture database) : IAsyncLifetime
{
    private const int Ayse = 1, Mehmet = 2, Zeynep = 3;

    public Task InitializeAsync() => database.DeleteAllTasksAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private HttpClient ClientFor(object? userId)
    {
        var client = database.Api.CreateClient();
        if (userId is not null)
            client.DefaultRequestHeaders.Add("X-User-Id", userId.ToString());
        return client;
    }

    private static object Body(int assigneeId, string title = "Raporu hazırla") =>
        new { title, assigneeId, priority = "High", dueDate = "2027-01-10" };

    private async Task<int> CreateTaskAsync(int assigneeId)
    {
        var response = await ClientFor(Ayse).PostAsJsonAsync("/tasks", Body(assigneeId));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
    }

    private Task<HttpResponseMessage> SetStatusAsync(int userId, int taskId, string status) =>
        ClientFor(userId).PutAsJsonAsync($"/tasks/{taskId}/status", new { status });

    private async Task<int> CreateInProgressTaskAsync(int assigneeId)
    {
        var id = await CreateTaskAsync(assigneeId);
        Assert.Equal(HttpStatusCode.OK, (await SetStatusAsync(assigneeId, id, "InProgress")).StatusCode);
        return id;
    }

    private async Task<JsonElement> GetTaskAsync(int id) =>
        await ClientFor(Ayse).GetFromJsonAsync<JsonElement>($"/tasks/{id}");

    private static async Task AssertProblemAsync(HttpStatusCode status, string code, HttpResponseMessage response)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(code, problem.GetProperty("code").GetString());
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("abc")]
    [InlineData("99")]
    public async Task Request_without_a_known_user_is_rejected(string? userId) =>
        await AssertProblemAsync(HttpStatusCode.Unauthorized, "unknown_user", await ClientFor(userId).GetAsync("/tasks"));

    [Fact]
    public async Task Task_moves_through_all_statuses_and_history_is_visible()
    {
        var id = await CreateInProgressTaskAsync(Mehmet);
        Assert.Equal(HttpStatusCode.OK, (await SetStatusAsync(Ayse, id, "Done")).StatusCode);

        var history = await ClientFor(Zeynep).GetFromJsonAsync<JsonElement>($"/tasks/{id}/status-changes");

        Assert.Equal(
            ["ToDo>InProgress by Mehmet", "InProgress>Done by Ayşe"],
            history.EnumerateArray().Select(c =>
                $"{c.GetProperty("fromStatus")}>{c.GetProperty("toStatus")} by {c.GetProperty("changedByName")}"));
    }

    [Fact]
    public async Task Skipping_a_status_is_rejected() =>
        await AssertProblemAsync(HttpStatusCode.Conflict, "invalid_status_transition",
            await SetStatusAsync(Mehmet, await CreateTaskAsync(Mehmet), "Done"));

    [Fact]
    public async Task Member_cannot_advance_someone_elses_task() =>
        await AssertProblemAsync(HttpStatusCode.Forbidden, "status_change_forbidden",
            await SetStatusAsync(Zeynep, await CreateTaskAsync(Mehmet), "InProgress"));

    [Fact]
    public async Task Task_is_done_only_after_all_subtasks_are_completed()
    {
        var id = await CreateInProgressTaskAsync(Mehmet);
        var client = ClientFor(Mehmet);
        var created = await client.PostAsJsonAsync($"/tasks/{id}/subtasks", new { title = "Verileri topla" });
        var subTaskId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();

        await AssertProblemAsync(HttpStatusCode.Conflict, "subtasks_not_completed", await SetStatusAsync(Mehmet, id, "Done"));

        (await client.PutAsync($"/tasks/{id}/subtasks/{subTaskId}/complete", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await SetStatusAsync(Mehmet, id, "Done")).StatusCode);
    }

    [Fact]
    public async Task In_progress_limit_holds_for_starting_and_for_reassigning()
    {
        for (var i = 0; i < 3; i++)
            await CreateInProgressTaskAsync(Mehmet);
        var fourth = await CreateTaskAsync(Mehmet);
        var zeyneps = await CreateInProgressTaskAsync(Zeynep);

        await AssertProblemAsync(HttpStatusCode.Conflict, "in_progress_limit_reached",
            await SetStatusAsync(Ayse, fourth, "InProgress"));
        await AssertProblemAsync(HttpStatusCode.Conflict, "in_progress_limit_reached",
            await ClientFor(Ayse).PutAsJsonAsync($"/tasks/{zeyneps}", Body(Mehmet, "Yeni başlık")));

        var unchanged = await GetTaskAsync(zeyneps);
        Assert.Equal(Zeynep, unchanged.GetProperty("assigneeId").GetInt32());
        Assert.Equal("Raporu hazırla", unchanged.GetProperty("title").GetString());
    }

    // Yarış her denemede ortaya çıkmayabilir, bu yüzden birkaç tur tekrarlanır.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public async Task In_progress_limit_holds_when_requests_arrive_at_the_same_time(int round)
    {
        await CreateInProgressTaskAsync(Mehmet);
        await CreateInProgressTaskAsync(Mehmet);
        var waiting = await CreateManyAsync(6, () => CreateTaskAsync(Mehmet));
        var zeyneps = await CreateManyAsync(3, () => CreateInProgressTaskAsync(Zeynep));

        // Sınıra tek yer kaldı. Hem başlatma hem atama istekleri aynı anda bu yere girmeye çalışıyor.
        var responses = await Task.WhenAll(
            waiting.Select(id => SetStatusAsync(Ayse, id, "InProgress"))
                .Concat(zeyneps.Select(id => ClientFor(Ayse).PutAsJsonAsync($"/tasks/{id}", Body(Mehmet)))));

        var active = await ClientFor(Ayse).GetFromJsonAsync<JsonElement>($"/tasks?assigneeId={Mehmet}&status=InProgress");
        Assert.True(active.GetProperty("totalCount").GetInt32() == 3, $"{round}. tur: {active.GetProperty("totalCount")} aktif görev");
        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(8, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    private static async Task<List<int>> CreateManyAsync(int count, Func<Task<int>> create)
    {
        var ids = new List<int>();
        for (var i = 0; i < count; i++)
            ids.Add(await create());
        return ids;
    }

    [Fact]
    public async Task Same_task_started_twice_at_the_same_time_is_recorded_once()
    {
        var id = await CreateTaskAsync(Mehmet);

        var responses = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => SetStatusAsync(Mehmet, id, "InProgress")));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        var history = await ClientFor(Ayse).GetFromJsonAsync<JsonElement>($"/tasks/{id}/status-changes");
        Assert.Equal(1, history.GetArrayLength());
    }

    [Fact]
    public async Task User_at_limit_can_still_edit_own_in_progress_task()
    {
        var id = await CreateInProgressTaskAsync(Mehmet);
        await CreateInProgressTaskAsync(Mehmet);
        await CreateInProgressTaskAsync(Mehmet);

        var response = await ClientFor(Mehmet).PutAsJsonAsync($"/tasks/{id}", Body(Mehmet, "Yeni başlık"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Yeni başlık", (await GetTaskAsync(id)).GetProperty("title").GetString());
    }

    [Fact]
    public async Task Status_cannot_be_changed_through_the_general_update()
    {
        var id = await CreateTaskAsync(Mehmet);

        var response = await ClientFor(Mehmet).PutAsJsonAsync($"/tasks/{id}",
            new { title = "x", assigneeId = Mehmet, priority = "Low", dueDate = "2027-01-10", status = "Done" });

        await AssertProblemAsync(HttpStatusCode.BadRequest, "validation_failed", response);
        Assert.Equal("ToDo", (await GetTaskAsync(id)).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Invalid_input_is_rejected()
    {
        var client = ClientFor(Ayse);

        await AssertProblemAsync(HttpStatusCode.BadRequest, "validation_failed", await client.PostAsJsonAsync("/tasks", Body(Mehmet, " ")));
        await AssertProblemAsync(HttpStatusCode.BadRequest, "validation_failed", await client.PostAsJsonAsync("/tasks", new { title = "Eksik" }));
        await AssertProblemAsync(HttpStatusCode.BadRequest, "validation_failed", await client.GetAsync("/tasks?page=0"));
        await AssertProblemAsync(HttpStatusCode.BadRequest, "validation_failed", await client.GetAsync("/tasks?status=7"));
        await AssertProblemAsync(HttpStatusCode.BadRequest, "assignee_not_found", await client.PostAsJsonAsync("/tasks", Body(99)));
    }

    [Fact]
    public async Task List_is_paged_and_filtered()
    {
        for (var i = 0; i < 3; i++)
            await CreateTaskAsync(Mehmet);
        var started = await CreateInProgressTaskAsync(Mehmet);
        await CreateTaskAsync(Zeynep);
        var client = ClientFor(Zeynep);

        var page = await client.GetFromJsonAsync<JsonElement>($"/tasks?assigneeId={Mehmet}&page=2&pageSize=3");
        Assert.Equal(4, page.GetProperty("totalCount").GetInt32());
        Assert.Single(page.GetProperty("items").EnumerateArray());

        var filtered = await client.GetFromJsonAsync<JsonElement>($"/tasks?assigneeId={Mehmet}&status=InProgress");
        Assert.Equal(started, Assert.Single(filtered.GetProperty("items").EnumerateArray()).GetProperty("id").GetInt32());
    }

    [Fact]
    public async Task Deleted_task_is_not_found()
    {
        var id = await CreateInProgressTaskAsync(Mehmet);
        var client = ClientFor(Zeynep);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"/tasks/{id}")).StatusCode);
        await AssertProblemAsync(HttpStatusCode.NotFound, "task_not_found", await client.GetAsync($"/tasks/{id}"));
    }
}
