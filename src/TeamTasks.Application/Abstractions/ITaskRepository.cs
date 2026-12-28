using TeamTasks.Domain;

namespace TeamTasks.Application.Abstractions;

public interface ITaskRepository : IRepository<TaskItem>
{
    Task<int> CountInProgressAsync(int assigneeId, CancellationToken cancellationToken = default);
}
