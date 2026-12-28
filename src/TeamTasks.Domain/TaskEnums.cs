namespace TeamTasks.Domain;

// "TaskStatus" adı System.Threading.Tasks.TaskStatus ile çakıştığı için kullanılmadı.
public enum TaskItemStatus
{
    ToDo,
    InProgress,
    Done
}

public enum TaskPriority
{
    Low,
    Medium,
    High
}
