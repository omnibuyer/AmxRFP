using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TodoApi.Data;
using TodoApi.Models;
using TodoApi.Validation;

namespace TodoApi.Endpoints;

public static class TodoEndpoints
{
    public static void MapTodoEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/todos").WithTags("Todos");

        group.MapGet("/", GetAll).WithName("GetTodos");
        group.MapGet("/{id:int}", GetById).WithName("GetTodo");
        group.MapPost("/", Create).WithName("CreateTodo").WithRequestValidation<CreateTodoRequest>();
        group.MapPut("/{id:int}", Update).WithName("UpdateTodo").WithRequestValidation<UpdateTodoRequest>();
        group.MapPatch("/{id:int}/status", UpdateStatus).WithName("UpdateTodoStatus").WithRequestValidation<UpdateStatusRequest>();
        group.MapPatch("/{id:int}/priority", UpdatePriority).WithName("UpdateTodoPriority").WithRequestValidation<UpdatePriorityRequest>();
        group.MapDelete("/{id:int}", Delete).WithName("DeleteTodo");
    }

    // Highest priority first, then earliest due date, with undated items last.
    private static async Task<Ok<List<TodoItem>>> GetAll(
        TodoDbContext db, CancellationToken ct, TodoStatus? status = null, TodoPriority? priority = null)
    {
        var query = db.Todos.AsNoTracking();

        if (status is not null)
            query = query.Where(t => t.Status == status);
        if (priority is not null)
            query = query.Where(t => t.Priority == priority);

        return TypedResults.Ok(await query
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenBy(t => t.Id)
            .ToListAsync(ct));
    }

    private static async Task<Results<Ok<TodoItem>, NotFound>> GetById(
        int id, TodoDbContext db, CancellationToken ct) =>
        await db.Todos.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct) is { } todo
            ? TypedResults.Ok(todo)
            : TypedResults.NotFound();

    private static async Task<CreatedAtRoute<TodoItem>> Create(
        CreateTodoRequest request, TodoDbContext db, CancellationToken ct)
    {
        var todo = new TodoItem
        {
            Title = request.Title,
            Description = request.Description,
            Priority = request.Priority,
            DueDate = request.DueDate
        };
        todo.SetStatus(request.Status);

        db.Todos.Add(todo);
        await db.SaveChangesAsync(ct);
        return TypedResults.CreatedAtRoute(todo, "GetTodo", new { id = todo.Id });
    }

    private static Task<Results<Ok<TodoItem>, NotFound>> Update(
        int id, UpdateTodoRequest request, TodoDbContext db, CancellationToken ct) =>
        Modify(id, db, todo =>
        {
            todo.Title = request.Title;
            todo.Description = request.Description;
            todo.Priority = request.Priority!.Value;
            todo.DueDate = request.DueDate;
            todo.SetStatus(request.Status!.Value);
        }, ct);

    private static Task<Results<Ok<TodoItem>, NotFound>> UpdateStatus(
        int id, UpdateStatusRequest request, TodoDbContext db, CancellationToken ct) =>
        Modify(id, db, todo => todo.SetStatus(request.Status!.Value), ct);

    private static Task<Results<Ok<TodoItem>, NotFound>> UpdatePriority(
        int id, UpdatePriorityRequest request, TodoDbContext db, CancellationToken ct) =>
        Modify(id, db, todo => todo.Priority = request.Priority!.Value, ct);

    private static async Task<Results<NoContent, NotFound>> Delete(
        int id, TodoDbContext db, CancellationToken ct) =>
        await db.Todos.Where(t => t.Id == id).ExecuteDeleteAsync(ct) > 0
            ? TypedResults.NoContent()
            : TypedResults.NotFound();

    private static async Task<Results<Ok<TodoItem>, NotFound>> Modify(
        int id, TodoDbContext db, Action<TodoItem> change, CancellationToken ct)
    {
        var todo = await db.Todos.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (todo is null)
            return TypedResults.NotFound();

        change(todo);
        todo.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return TypedResults.Ok(todo);
    }
}
