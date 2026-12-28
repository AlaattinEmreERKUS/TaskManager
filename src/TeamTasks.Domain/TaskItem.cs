using TeamTasks.Domain.Exceptions;

namespace TeamTasks.Domain;

/// <summary>
/// Görev ve iş kuralları. Durum ile atanan kişi dışarıdan doğrudan yazılamaz;
/// yalnızca kuralları denetleyen metotlarla değişir.
/// </summary>
public class TaskItem
{
    public const int MaxInProgressPerUser = 3;

    private readonly List<SubTask> _subTasks = [];
    private readonly List<StatusChange> _statusChanges = [];

    public TaskItem(string title, int assigneeId, TaskPriority priority, DateOnly dueDate, DateTimeOffset createdAt)
    {
        Title = title;
        AssigneeId = assigneeId;
        Priority = priority;
        DueDate = dueDate;
        CreatedAt = createdAt;
    }

    public int Id { get; private set; }
    public string Title { get; private set; }
    public int AssigneeId { get; private set; }
    public TaskPriority Priority { get; private set; }
    public DateOnly DueDate { get; private set; }
    public TaskItemStatus Status { get; private set; } = TaskItemStatus.ToDo;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? StartedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    public IReadOnlyCollection<SubTask> SubTasks => _subTasks;
    public IReadOnlyCollection<StatusChange> StatusChanges => _statusChanges;

    public void UpdateDetails(string title, TaskPriority priority, DateOnly dueDate)
    {
        Title = title;
        Priority = priority;
        DueDate = dueDate;
    }

    /// <param name="assigneeInProgressCount">Görevin atandığı kişinin şu an In Progress olan görev sayısı.</param>
    public void ChangeStatus(TaskItemStatus target, User actor, int assigneeInProgressCount, DateTimeOffset now)
    {
        EnsureCanChangeStatus(actor);

        switch (Status, target)
        {
            case (TaskItemStatus.ToDo, TaskItemStatus.InProgress):
                EnsureBelowInProgressLimit(assigneeInProgressCount);
                StartedAt = now;
                break;

            case (TaskItemStatus.InProgress, TaskItemStatus.Done):
                EnsureAllSubTasksCompleted();
                CompletedAt = now;
                break;

            default:
                throw new RuleViolationException(
                    "invalid_status_transition",
                    $"Görev {Status} durumundan {target} durumuna geçirilemez. Sıra: ToDo, InProgress, Done.");
        }

        _statusChanges.Add(new StatusChange(Status, target, actor.Id, now));
        Status = target;
    }

    /// <param name="newAssigneeInProgressCount">Yeni atanacak kişinin şu an In Progress olan görev sayısı.</param>
    public void AssignTo(int newAssigneeId, int newAssigneeInProgressCount)
    {
        if (newAssigneeId == AssigneeId)
            return;

        // Tamamlanan görev raporda, onu bitiren kişinin ortalamasına sayılır.
        if (Status == TaskItemStatus.Done)
            throw new RuleViolationException("task_already_done", "Tamamlanmış görev başka birine atanamaz.");

        if (Status == TaskItemStatus.InProgress)
            EnsureBelowInProgressLimit(newAssigneeInProgressCount);

        AssigneeId = newAssigneeId;
    }

    public SubTask AddSubTask(string title)
    {
        // İzin verilseydi Done bir görevin tamamlanmamış alt görevi olabilirdi (2. kural).
        if (Status == TaskItemStatus.Done)
            throw new RuleViolationException("task_already_done", "Tamamlanmış göreve alt görev eklenemez.");

        var subTask = new SubTask(title);
        _subTasks.Add(subTask);
        return subTask;
    }

    private void EnsureCanChangeStatus(User actor)
    {
        if (actor.Id != AssigneeId && !actor.IsManager)
            throw new ActionForbiddenException(
                "status_change_forbidden",
                "Görevin durumunu yalnızca atanan kişi veya bir yönetici değiştirebilir.");
    }

    private void EnsureAllSubTasksCompleted()
    {
        var remaining = _subTasks.Count(s => !s.IsCompleted);
        if (remaining > 0)
            throw new RuleViolationException(
                "subtasks_not_completed",
                $"Görev tamamlanamaz: {_subTasks.Count} alt görevin {remaining} tanesi tamamlanmadı.");
    }

    private static void EnsureBelowInProgressLimit(int inProgressCount)
    {
        if (inProgressCount >= MaxInProgressPerUser)
            throw new RuleViolationException(
                "in_progress_limit_reached",
                $"Bir kullanıcının aynı anda en fazla {MaxInProgressPerUser} görevi InProgress olabilir.");
    }
}
