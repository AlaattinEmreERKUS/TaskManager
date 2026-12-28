using Microsoft.EntityFrameworkCore;
using TeamTasks.Application.Abstractions;
using TeamTasks.Application.Tasks;
using TeamTasks.Domain;

namespace TeamTasks.Infrastructure.Repositories;

public class TaskRepository(AppDbContext context) : Repository<TaskItem>(context), ITaskRepository
{
    // Alt görevler her zaman birlikte yüklenir. Yüklenmeseydi TaskItem listeyi boş görür
    // ve tamamlanmamış alt görevi olan bir görevin Done yapılmasına izin verirdi.
    public override Task<TaskItem?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Context.Tasks.Include(t => t.SubTasks).FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<int> CountInProgressAsync(int assigneeId, CancellationToken cancellationToken = default) =>
        Context.Tasks.CountAsync(
            t => t.AssigneeId == assigneeId && t.Status == TaskItemStatus.InProgress, cancellationToken);

    public async Task<PagedResult<TaskSummary>> ListAsync(TaskListQuery query, CancellationToken cancellationToken = default)
    {
        var tasks = Context.Tasks.AsNoTracking();
        if (query.Status is { } status)
            tasks = tasks.Where(t => t.Status == status);
        if (query.AssigneeId is { } assigneeId)
            tasks = tasks.Where(t => t.AssigneeId == assigneeId);

        var totalCount = await tasks.CountAsync(cancellationToken);
        var items = await tasks
            .OrderByDescending(t => t.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(t => new TaskSummary(t.Id, t.Title, t.AssigneeId, t.Priority, t.DueDate, t.Status))
            .ToListAsync(cancellationToken);

        return new PagedResult<TaskSummary>(items, query.Page, query.PageSize, totalCount);
    }

    public async Task<IReadOnlyList<StatusChangeResponse>> GetStatusChangesAsync(
        int taskId, CancellationToken cancellationToken = default) =>
        await (from change in Context.Set<StatusChange>()
               join user in Context.Users on change.ChangedByUserId equals user.Id
               where change.TaskItemId == taskId
               orderby change.Id
               select new StatusChangeResponse(
                   change.FromStatus, change.ToStatus, user.Id, user.Name, change.ChangedAt))
            .ToListAsync(cancellationToken);
}
