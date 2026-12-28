using Microsoft.EntityFrameworkCore;
using TeamTasks.Domain;
using TeamTasks.Domain.Exceptions;
using TeamTasks.Infrastructure.Repositories;

namespace TeamTasks.IntegrationTests;

[Collection(DatabaseCollection.Name)]
public class PersistenceTests(DatabaseFixture database) : IAsyncLifetime
{
    public Task InitializeAsync() => database.DeleteAllTasksAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 0, 0, TimeSpan.Zero);

    private static TaskItem NewTask(int assigneeId) =>
        new("Raporu hazırla", assigneeId, TaskPriority.High, new DateOnly(2027, 1, 10), Now);

    [Fact]
    public async Task Initial_users_exist_after_migration()
    {
        await using var context = database.CreateContext();

        var users = await context.Users.OrderBy(u => u.Id).Select(u => new { u.Id, u.Name, u.Role }).ToListAsync();

        Assert.Equal(
            [(1, "Ayşe", UserRole.Manager), (2, "Mehmet", UserRole.Member), (3, "Zeynep", UserRole.Member), (4, "Can", UserRole.Member)],
            users.Select(u => (u.Id, u.Name, u.Role)));
    }

    [Fact]
    public async Task Loaded_task_still_knows_its_open_subtasks()
    {
        await using var arrange = database.CreateContext();
        var mehmet = await arrange.Users.SingleAsync(u => u.Id == 2);
        var task = NewTask(mehmet.Id);
        task.AddSubTask("Tamamlanmamış");
        task.ChangeStatus(TaskItemStatus.InProgress, mehmet, 0, Now);
        arrange.Add(task);
        await arrange.SaveChangesAsync();

        await using var context = database.CreateContext();
        var loaded = await new TaskRepository(context).GetByIdAsync(task.Id);

        var exception = Assert.Throws<RuleViolationException>(
            () => loaded!.ChangeStatus(TaskItemStatus.Done, mehmet, 1, Now));
        Assert.Equal("subtasks_not_completed", exception.Code);
    }

    [Fact]
    public async Task Only_in_progress_tasks_of_the_given_user_are_counted()
    {
        await using var context = database.CreateContext();
        var can = await context.Users.SingleAsync(u => u.Id == 4);
        var started = NewTask(can.Id);
        started.ChangeStatus(TaskItemStatus.InProgress, can, 0, Now);
        context.AddRange(started, NewTask(can.Id));
        await context.SaveChangesAsync();

        Assert.Equal(1, await new TaskRepository(context).CountInProgressAsync(can.Id));
    }

    [Fact]
    public async Task Deleting_a_task_deletes_its_subtasks_and_history()
    {
        await using var arrange = database.CreateContext();
        var zeynep = await arrange.Users.SingleAsync(u => u.Id == 3);
        var task = NewTask(zeynep.Id);
        task.AddSubTask("Bir");
        task.ChangeStatus(TaskItemStatus.InProgress, zeynep, 0, Now);
        arrange.Add(task);
        await arrange.SaveChangesAsync();

        await using var context = database.CreateContext();
        var repository = new TaskRepository(context);
        repository.Remove((await repository.GetByIdAsync(task.Id))!);
        await context.SaveChangesAsync();

        Assert.Null(await repository.GetByIdAsync(task.Id));
        Assert.False(await context.Set<SubTask>().AnyAsync(s => s.TaskItemId == task.Id));
        Assert.False(await context.Set<StatusChange>().AnyAsync(c => c.TaskItemId == task.Id));
    }
}
