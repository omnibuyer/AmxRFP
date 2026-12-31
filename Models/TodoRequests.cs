namespace TodoApi.Models;

// Validation rules are in Validation/TodoRequestValidators.cs.
public record CreateTodoRequest(
    string Title,
    string? Description = null,
    TodoStatus Status = TodoStatus.Pending,
    TodoPriority Priority = TodoPriority.Medium,
    DateOnly? DueDate = null);

// PUT replaces the whole item, so status and priority must be sent explicitly.
public record UpdateTodoRequest(
    string Title,
    string? Description,
    TodoStatus? Status,
    TodoPriority? Priority,
    DateOnly? DueDate);

public record UpdateStatusRequest(TodoStatus? Status);

public record UpdatePriorityRequest(TodoPriority? Priority);
