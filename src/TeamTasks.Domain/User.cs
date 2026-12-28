namespace TeamTasks.Domain;

public enum UserRole
{
    Member,
    Manager
}

public class User(int id, string name, UserRole role)
{
    public int Id { get; private set; } = id;
    public string Name { get; private set; } = name;
    public UserRole Role { get; private set; } = role;

    public bool IsManager => Role == UserRole.Manager;
}
