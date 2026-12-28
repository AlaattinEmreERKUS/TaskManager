using TeamTasks.Domain;

namespace TeamTasks.Application.Tasks;

public record TaskSummary(
    int Id, string Title, int AssigneeId, TaskPriority Priority, DateOnly DueDate, TaskItemStatus Status);

public record TaskDetail(
    int Id,
    string Title,
    int AssigneeId,
    TaskPriority Priority,
    DateOnly DueDate,
    TaskItemStatus Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? CompletedAt,
    IReadOnlyList<SubTaskResponse> SubTasks)
{
    public static TaskDetail From(TaskItem task) =>
        new(task.Id, task.Title, task.AssigneeId, task.Priority, task.DueDate, task.Status,
            task.CreatedAt, task.StartedAt, task.CompletedAt,
            task.SubTasks.OrderBy(s => s.Id).Select(SubTaskResponse.From).ToList());
}

public record SubTaskResponse(int Id, string Title, bool IsCompleted)
{
    public static SubTaskResponse From(SubTask subTask) => new(subTask.Id, subTask.Title, subTask.IsCompleted);
}

public record StatusChangeResponse(
    TaskItemStatus FromStatus, TaskItemStatus ToStatus, int ChangedByUserId, string ChangedByName, DateTimeOffset ChangedAt);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
