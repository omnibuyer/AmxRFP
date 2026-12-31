namespace TodoApi.Models;

public enum TodoStatus
{
    Pending,
    InProgress,
    Completed,
    Cancelled
}

// Stored as an integer, so the declaration order is also the sort order.
public enum TodoPriority
{
    Low,
    Medium,
    High,
    Urgent
}

public class TodoItem
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public string? Description { get; set; }
    public TodoStatus Status { get; private set; } = TodoStatus.Pending;
    public TodoPriority Priority { get; set; } = TodoPriority.Medium;
    public DateOnly? DueDate { get; set; }
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; private set; }

    /// <summary>Changes the status and keeps <see cref="CompletedAt"/> in step with it.</summary>
    public void SetStatus(TodoStatus status)
    {
        Status = status;
        CompletedAt = status == TodoStatus.Completed ? CompletedAt ?? DateTime.UtcNow : null;
    }
}
