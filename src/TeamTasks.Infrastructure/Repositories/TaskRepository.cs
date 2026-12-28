using Microsoft.EntityFrameworkCore;
using TeamTasks.Application.Abstractions;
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
}
