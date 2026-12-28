namespace TeamTasks.Domain;

public class SubTask
{
    internal SubTask(string title) => Title = title;

    public int Id { get; private set; }
    public int TaskItemId { get; private set; }
    public string Title { get; private set; }
    public bool IsCompleted { get; private set; }

    public void Complete() => IsCompleted = true;
}
