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

    public Task<TaskDetail> UpdateAsync(int id, SaveTaskRequest request, CancellationToken cancellationToken) =>
        unitOfWork.InTransactionAsync(async () =>
        {
            var task = await LockTaskAsync(id, cancellationToken);
            var assigneeId = request.AssigneeId!.Value;
            await EnsureAssigneeExistsAsync(assigneeId, cancellationToken);

            task.AssignTo(assigneeId, await LockAndCountInProgressAsync(assigneeId, cancellationToken));
            task.UpdateDetails(request.Title!, request.Priority!.Value, request.DueDate!.Value);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return TaskDetail.From(task);
        }, cancellationToken);

    public Task DeleteAsync(int id, CancellationToken cancellationToken) =>
        unitOfWork.InTransactionAsync(async () =>
        {
            var task = await LockTaskAsync(id, cancellationToken);
            tasks.Remove(task);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return task.Id;
        }, cancellationToken);

    public Task<TaskDetail> ChangeStatusAsync(
        int id, TaskItemStatus target, User actor, CancellationToken cancellationToken) =>
        unitOfWork.InTransactionAsync(async () =>
        {
            var task = await LockTaskAsync(id, cancellationToken);
            var inProgressCount = await LockAndCountInProgressAsync(task.AssigneeId, cancellationToken);

            task.ChangeStatus(target, actor, inProgressCount, clock.GetUtcNow());
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return TaskDetail.From(task);
        }, cancellationToken);

    public async Task<IReadOnlyList<StatusChangeResponse>> GetStatusChangesAsync(int id, CancellationToken cancellationToken)
    {
        await FindTaskAsync(id, cancellationToken);
        return await tasks.GetStatusChangesAsync(id, cancellationToken);
    }

    public Task<SubTaskResponse> AddSubTaskAsync(int taskId, string title, CancellationToken cancellationToken) =>
        unitOfWork.InTransactionAsync(async () =>
        {
            var task = await LockTaskAsync(taskId, cancellationToken);
            var subTask = task.AddSubTask(title);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return SubTaskResponse.From(subTask);
        }, cancellationToken);

    public Task<SubTaskResponse> CompleteSubTaskAsync(int taskId, int subTaskId, CancellationToken cancellationToken) =>
        unitOfWork.InTransactionAsync(async () =>
        {
            var task = await LockTaskAsync(taskId, cancellationToken);
            var subTask = task.SubTasks.FirstOrDefault(s => s.Id == subTaskId)
                ?? throw new NotFoundException("subtask_not_found", $"{taskId} numaralı görevde {subTaskId} numaralı alt görev yok.");

            subTask.Complete();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return SubTaskResponse.From(subTask);
        }, cancellationToken);

    private async Task<TaskItem> FindTaskAsync(int id, CancellationToken cancellationToken) =>
        await tasks.GetByIdAsync(id, cancellationToken)
        ?? throw new NotFoundException("task_not_found", $"{id} numaralı görev bulunamadı.");

    // Kilit sırası her işlemde aynı: önce görev, sonra atanan kişi.
    // Görev, kilit alındıktan sonra ayrı bir sorguyla okunur; böylece beklerken yapılan değişiklikler de görülür.
    private async Task<TaskItem> LockTaskAsync(int id, CancellationToken cancellationToken)
    {
        await tasks.LockAsync(id, cancellationToken);
        return await FindTaskAsync(id, cancellationToken);
    }

    // Kişinin satırı kilitliyken başka bir istek onun aktif görev sayısını artıramaz,
    // yani okunan sayı kaydetme anına kadar doğru kalır.
    private async Task<int> LockAndCountInProgressAsync(int assigneeId, CancellationToken cancellationToken)
    {
        await users.LockAsync(assigneeId, cancellationToken);
        return await tasks.CountInProgressAsync(assigneeId, cancellationToken);
    }

    private async Task EnsureAssigneeExistsAsync(int userId, CancellationToken cancellationToken)
    {
        if (await users.GetByIdAsync(userId, cancellationToken) is null)
            throw new InvalidRequestException("assignee_not_found", $"Görev atanacak {userId} numaralı kullanıcı bulunamadı.");
    }
}
