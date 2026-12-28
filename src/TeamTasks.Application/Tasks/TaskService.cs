using TeamTasks.Application.Abstractions;
using TeamTasks.Application.Exceptions;
using TeamTasks.Domain;

namespace TeamTasks.Application.Tasks;

/// <summary>
/// Görev işlemlerini yürütür: gerekli veriyi getirir, kararı TaskItem'a bırakır, sonucu kaydeder.
/// </summary>
public class TaskService(
    ITaskRepository tasks,
    IRepository<User> users,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public Task<PagedResult<TaskSummary>> ListAsync(TaskListQuery query, CancellationToken cancellationToken) =>
        tasks.ListAsync(query, cancellationToken);

    public async Task<TaskDetail> GetAsync(int id, CancellationToken cancellationToken) =>
        TaskDetail.From(await FindTaskAsync(id, cancellationToken));

    public async Task<TaskDetail> CreateAsync(SaveTaskRequest request, CancellationToken cancellationToken)
    {
        await EnsureAssigneeExistsAsync(request.AssigneeId!.Value, cancellationToken);

        var task = new TaskItem(
            request.Title!, request.AssigneeId.Value, request.Priority!.Value, request.DueDate!.Value, clock.GetUtcNow());
        tasks.Add(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return TaskDetail.From(task);
    }

    public async Task<TaskDetail> UpdateAsync(int id, SaveTaskRequest request, CancellationToken cancellationToken)
    {
        var task = await FindTaskAsync(id, cancellationToken);
        var assigneeId = request.AssigneeId!.Value;
        await EnsureAssigneeExistsAsync(assigneeId, cancellationToken);

        task.AssignTo(assigneeId, await tasks.CountInProgressAsync(assigneeId, cancellationToken));
        task.UpdateDetails(request.Title!, request.Priority!.Value, request.DueDate!.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return TaskDetail.From(task);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken)
    {
        tasks.Remove(await FindTaskAsync(id, cancellationToken));
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<TaskDetail> ChangeStatusAsync(
        int id, TaskItemStatus target, User actor, CancellationToken cancellationToken)
    {
        var task = await FindTaskAsync(id, cancellationToken);
        var inProgressCount = await tasks.CountInProgressAsync(task.AssigneeId, cancellationToken);

        task.ChangeStatus(target, actor, inProgressCount, clock.GetUtcNow());
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return TaskDetail.From(task);
    }

    public async Task<IReadOnlyList<StatusChangeResponse>> GetStatusChangesAsync(int id, CancellationToken cancellationToken)
    {
        await FindTaskAsync(id, cancellationToken);
        return await tasks.GetStatusChangesAsync(id, cancellationToken);
    }

    public async Task<SubTaskResponse> AddSubTaskAsync(int taskId, string title, CancellationToken cancellationToken)
    {
        var task = await FindTaskAsync(taskId, cancellationToken);
        var subTask = task.AddSubTask(title);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return SubTaskResponse.From(subTask);
    }

    public async Task<SubTaskResponse> CompleteSubTaskAsync(int taskId, int subTaskId, CancellationToken cancellationToken)
    {
        var task = await FindTaskAsync(taskId, cancellationToken);
        var subTask = task.SubTasks.FirstOrDefault(s => s.Id == subTaskId)
            ?? throw new NotFoundException("subtask_not_found", $"{taskId} numaralı görevde {subTaskId} numaralı alt görev yok.");

        subTask.Complete();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return SubTaskResponse.From(subTask);
    }

    private async Task<TaskItem> FindTaskAsync(int id, CancellationToken cancellationToken) =>
        await tasks.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("task_not_found", $"{id} numaralı görev bulunamadı.");

    private async Task EnsureAssigneeExistsAsync(int userId, CancellationToken cancellationToken)
    {
        if (await users.GetByIdAsync(userId, cancellationToken) is null)
            throw new InvalidRequestException("assignee_not_found", $"Görev atanacak {userId} numaralı kullanıcı bulunamadı.");
    }
}
