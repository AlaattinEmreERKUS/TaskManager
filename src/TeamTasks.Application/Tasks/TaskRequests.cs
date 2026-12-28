using System.ComponentModel.DataAnnotations;
using TeamTasks.Domain;

namespace TeamTasks.Application.Tasks;

/// <summary>Görev oluştururken ve güncellerken gönderilen alanlar. Durum burada yoktur, ayrı adresten değişir.</summary>
public record SaveTaskRequest
{
    [Required, StringLength(200)]
    public string? Title { get; init; }

    [Required]
    public int? AssigneeId { get; init; }

    [Required]
    public TaskPriority? Priority { get; init; }

    [Required]
    public DateOnly? DueDate { get; init; }
}

public record ChangeStatusRequest
{
    [Required]
    public TaskItemStatus? Status { get; init; }
}

public record AddSubTaskRequest
{
    [Required, StringLength(200)]
    public string? Title { get; init; }
}

public record TaskListQuery
{
    public TaskItemStatus? Status { get; init; }

    public int? AssigneeId { get; init; }

    [Range(1, 1_000_000)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;
}
