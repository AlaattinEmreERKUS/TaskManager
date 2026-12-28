using TeamTasks.Domain.Exceptions;

namespace TeamTasks.Domain.Tests;

public class TaskItemTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 4, 9, 0, 0, TimeSpan.Zero);

    private readonly User _manager = new(1, "Ayşe", UserRole.Manager);
    private readonly User _mehmet = new(2, "Mehmet", UserRole.Member);
    private readonly User _zeynep = new(3, "Zeynep", UserRole.Member);

    private TaskItem NewTask() =>
        new("Raporu hazırla", _mehmet.Id, TaskPriority.Medium, new DateOnly(2027, 1, 10), Now);

    private TaskItem InProgressTask()
    {
        var task = NewTask();
        task.ChangeStatus(TaskItemStatus.InProgress, _mehmet, 0, Now);
        return task;
    }

    private TaskItem DoneTask()
    {
        var task = InProgressTask();
        task.ChangeStatus(TaskItemStatus.Done, _mehmet, 1, Now);
        return task;
    }

    private static void AssertViolation(string code, Action action) =>
        Assert.Equal(code, Assert.Throws<RuleViolationException>(action).Code);

    [Fact]
    public void New_task_starts_as_todo() => Assert.Equal(TaskItemStatus.ToDo, NewTask().Status);

    // Kural 1
    [Fact]
    public void Todo_task_cannot_jump_to_done()
    {
        var task = NewTask();

        AssertViolation("invalid_status_transition",
            () => task.ChangeStatus(TaskItemStatus.Done, _mehmet, 0, Now));
        Assert.Equal(TaskItemStatus.ToDo, task.Status);
        Assert.Empty(task.StatusChanges);
    }

    [Theory]
    [InlineData(TaskItemStatus.ToDo)]
    [InlineData(TaskItemStatus.InProgress)]
    [InlineData(TaskItemStatus.Done)]
    [InlineData((TaskItemStatus)3)]
    public void Done_task_cannot_move_anywhere(TaskItemStatus target) =>
        AssertViolation("invalid_status_transition",
            () => DoneTask().ChangeStatus(target, _mehmet, 0, Now));

    [Fact]
    public void In_progress_task_cannot_go_back() =>
        AssertViolation("invalid_status_transition",
            () => InProgressTask().ChangeStatus(TaskItemStatus.ToDo, _mehmet, 1, Now));

    // Kural 2
    [Fact]
    public void Task_with_open_subtask_cannot_be_done_until_all_are_completed()
    {
        var task = InProgressTask();
        var subTasks = new[] { "Bir", "İki", "Üç" }.Select(task.AddSubTask).ToList();
        subTasks[0].Complete();
        subTasks[1].Complete();

        AssertViolation("subtasks_not_completed",
            () => task.ChangeStatus(TaskItemStatus.Done, _mehmet, 1, Now));

        subTasks[2].Complete();
        task.ChangeStatus(TaskItemStatus.Done, _mehmet, 1, Now);
        Assert.Equal(TaskItemStatus.Done, task.Status);
    }

    [Fact]
    public void Subtask_cannot_be_added_to_done_task() =>
        AssertViolation("task_already_done", () => DoneTask().AddSubTask("Geç kalan"));

    // Kural 3
    [Fact]
    public void Third_in_progress_task_is_allowed_but_fourth_is_not()
    {
        NewTask().ChangeStatus(TaskItemStatus.InProgress, _mehmet, 2, Now);

        AssertViolation("in_progress_limit_reached",
            () => NewTask().ChangeStatus(TaskItemStatus.InProgress, _mehmet, 3, Now));
    }

    [Fact]
    public void Manager_cannot_exceed_the_assignees_limit() =>
        AssertViolation("in_progress_limit_reached",
            () => NewTask().ChangeStatus(TaskItemStatus.InProgress, _manager, 3, Now));

    [Fact]
    public void In_progress_task_cannot_be_assigned_to_user_at_limit()
    {
        var task = InProgressTask();

        AssertViolation("in_progress_limit_reached", () => task.AssignTo(_zeynep.Id, 3));
        Assert.Equal(_mehmet.Id, task.AssigneeId);
    }

    [Fact]
    public void Todo_task_can_be_assigned_to_user_at_limit()
    {
        var task = NewTask();

        task.AssignTo(_zeynep.Id, 3);

        Assert.Equal(_zeynep.Id, task.AssigneeId);
    }

    [Fact]
    public void Done_task_cannot_be_reassigned() =>
        AssertViolation("task_already_done", () => DoneTask().AssignTo(_zeynep.Id, 0));

    // Kural 4
    [Fact]
    public void Member_cannot_change_status_of_someone_elses_task()
    {
        var exception = Assert.Throws<ActionForbiddenException>(
            () => NewTask().ChangeStatus(TaskItemStatus.InProgress, _zeynep, 0, Now));

        Assert.Equal("status_change_forbidden", exception.Code);
    }

    [Fact]
    public void Manager_can_change_status_of_someone_elses_task()
    {
        var task = NewTask();

        task.ChangeStatus(TaskItemStatus.InProgress, _manager, 0, Now);

        Assert.Equal(TaskItemStatus.InProgress, task.Status);
    }

    // Kural 5
    [Fact]
    public void Every_status_change_is_recorded_with_who_when_and_what()
    {
        var task = NewTask();
        task.ChangeStatus(TaskItemStatus.InProgress, _mehmet, 0, Now);
        task.ChangeStatus(TaskItemStatus.Done, _manager, 1, Now.AddHours(5));

        Assert.Collection(task.StatusChanges,
            c => Assert.Equal(
                (TaskItemStatus.ToDo, TaskItemStatus.InProgress, _mehmet.Id, Now),
                (c.FromStatus, c.ToStatus, c.ChangedByUserId, c.ChangedAt)),
            c => Assert.Equal(
                (TaskItemStatus.InProgress, TaskItemStatus.Done, _manager.Id, Now.AddHours(5)),
                (c.FromStatus, c.ToStatus, c.ChangedByUserId, c.ChangedAt)));
        Assert.Equal(Now, task.StartedAt);
        Assert.Equal(Now.AddHours(5), task.CompletedAt);
    }
}
