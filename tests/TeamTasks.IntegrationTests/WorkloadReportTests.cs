using System.Net.Http.Json;
using TeamTasks.Application.Reports;
using TeamTasks.Domain;
using TeamTasks.Infrastructure.Repositories;

namespace TeamTasks.IntegrationTests;

[Collection(DatabaseCollection.Name)]
public class WorkloadReportTests(DatabaseFixture database) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2027, 2, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2027, 2, 1);

    private readonly User _mehmet = new(2, "Mehmet", UserRole.Member);

    public Task InitializeAsync() => database.DeleteAllTasksAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private TaskItem NewTask(DateOnly dueDate) => new("Görev", _mehmet.Id, TaskPriority.Low, dueDate, Now.AddDays(-90));

    private TaskItem CompletedTask(DateTimeOffset completedAt, int hours)
    {
        var task = NewTask(Today.AddDays(-50));
        task.ChangeStatus(TaskItemStatus.InProgress, _mehmet, 0, completedAt.AddHours(-hours));
        task.ChangeStatus(TaskItemStatus.Done, _mehmet, 0, completedAt);
        return task;
    }

    [Fact]
    public async Task Report_counts_open_overdue_and_recent_completions_for_every_user()
    {
        await using var context = database.CreateContext();
        var inProgressAndLate = NewTask(Today.AddDays(-1));
        inProgressAndLate.ChangeStatus(TaskItemStatus.InProgress, _mehmet, 0, Now.AddDays(-40));
        context.AddRange(
            NewTask(Today.AddDays(-1)), // gecikmiş
            inProgressAndLate,          // gecikmiş
            NewTask(Today),             // son günü bugün, gecikmiş değil
            CompletedTask(Now.AddDays(-1), hours: 10),
            CompletedTask(Now.AddDays(-29), hours: 20),
            CompletedTask(Now.AddDays(-31), hours: 500)); // 30 günden eski, ortalamaya girmez
        await context.SaveChangesAsync();

        var report = await new ReportRepository(context).GetWorkloadAsync(Today, Now.AddDays(-30));

        Assert.Equal(
            [
                new WorkloadRow(1, "Ayşe", 0, 0, null),
                new WorkloadRow(2, "Mehmet", 3, 2, 15),
                new WorkloadRow(3, "Zeynep", 0, 0, null),
                new WorkloadRow(4, "Can", 0, 0, null)
            ],
            report);
    }

    [Fact]
    public async Task Report_is_available_through_the_api()
    {
        var client = database.Api.CreateClient();
        client.DefaultRequestHeaders.Add("X-User-Id", "3");

        var report = await client.GetFromJsonAsync<List<WorkloadRow>>("/reports/workload");

        Assert.Equal(["Ayşe", "Mehmet", "Zeynep", "Can"], report!.Select(r => r.UserName));
    }
}
