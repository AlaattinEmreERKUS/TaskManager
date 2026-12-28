namespace TeamTasks.Domain;

/// <summary>Bir durum değişikliğinin kaydı: kim, ne zaman, hangi durumdan hangi duruma.</summary>
public class StatusChange
{
    internal StatusChange(TaskItemStatus fromStatus, TaskItemStatus toStatus, int changedByUserId, DateTimeOffset changedAt)
    {
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedByUserId = changedByUserId;
        ChangedAt = changedAt;
    }

    public int Id { get; private set; }
    public int TaskItemId { get; private set; }
    public TaskItemStatus FromStatus { get; private set; }
    public TaskItemStatus ToStatus { get; private set; }
    public int ChangedByUserId { get; private set; }
    public DateTimeOffset ChangedAt { get; private set; }
}
