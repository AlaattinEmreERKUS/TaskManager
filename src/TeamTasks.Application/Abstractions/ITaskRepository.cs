using TeamTasks.Application.Tasks;
using TeamTasks.Domain;

namespace TeamTasks.Application.Abstractions;

public interface ITaskRepository : IRepository<TaskItem>
{
    Task<int> CountInProgressAsync(int assigneeId, CancellationToken cancellationToken = default);
    Task<PagedResult<TaskSummary>> ListAsync(TaskListQuery query, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<StatusChangeResponse>> GetStatusChangesAsync(int taskId, CancellationToken cancellationToken = default);
}
