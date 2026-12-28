namespace TeamTasks.Infrastructure.Idempotency;

public class IdempotencyRecord
{
    public int UserId { get; init; }
    public required string Key { get; init; }
    public required string RequestHash { get; init; }
    public int StatusCode { get; init; }
    public string? Location { get; init; }
    public required string Body { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
