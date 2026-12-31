using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using TodoApi.Caching;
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
        TodoDbContext db, TodoCache cache, CancellationToken ct, TodoStatus? status = null, TodoPriority? priority = null)
    {
        // Query binding accepts any number as an enum. Nothing can match these, so keep them out of the cache.
        if (status is { } s && !Enum.IsDefined(s) || priority is { } p && !Enum.IsDefined(p))
            return TypedResults.Ok(new List<TodoItem>());

        var todos = await cache.GetOrLoadAsync(("todos", status, priority), () => LoadAll(db, status, priority, ct)!);
        return TypedResults.Ok(todos);
    }

    private static Task<List<TodoItem>> LoadAll(
        TodoDbContext db, TodoStatus? status, TodoPriority? priority, CancellationToken ct)
    {
        var query = db.Todos.AsNoTracking();

        if (status is not null)
            query = query.Where(t => t.Status == status);
        if (priority is not null)
            query = query.Where(t => t.Priority == priority);

        return query
            .OrderByDescending(t => t.Priority)
            .ThenBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenBy(t => t.Id)
            .ToListAsync(ct);
    }

    private static async Task<Results<Ok<TodoItem>, NotFound>> GetById(
        int id, TodoDbContext db, TodoCache cache, CancellationToken ct) =>
        await cache.GetOrLoadAsync(("todo", id),
            () => db.Todos.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct)) is { } todo
            ? TypedResults.Ok(todo)
            : TypedResults.NotFound();

    private static async Task<CreatedAtRoute<TodoItem>> Create(
        CreateTodoRequest request, TodoDbContext db, TodoCache cache, CancellationToken ct)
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
        cache.Clear();
        return TypedResults.CreatedAtRoute(todo, "GetTodo", new { id = todo.Id });
    }

    private static Task<Results<Ok<TodoItem>, NotFound>> Update(
        int id, UpdateTodoRequest request, TodoDbContext db, TodoCache cache, CancellationToken ct) =>
        Modify(id, db, cache, todo =>
        {
            todo.Title = request.Title;
            todo.Description = request.Description;
            todo.Priority = request.Priority!.Value;
            todo.DueDate = request.DueDate;
            todo.SetStatus(request.Status!.Value);
        }, ct);

    private static Task<Results<Ok<TodoItem>, NotFound>> UpdateStatus(
        int id, UpdateStatusRequest request, TodoDbContext db, TodoCache cache, CancellationToken ct) =>
        Modify(id, db, cache, todo => todo.SetStatus(request.Status!.Value), ct);

    private static Task<Results<Ok<TodoItem>, NotFound>> UpdatePriority(
        int id, UpdatePriorityRequest request, TodoDbContext db, TodoCache cache, CancellationToken ct) =>
        Modify(id, db, cache, todo => todo.Priority = request.Priority!.Value, ct);

    private static async Task<Results<NoContent, NotFound>> Delete(
        int id, TodoDbContext db, TodoCache cache, CancellationToken ct)
    {
        if (await db.Todos.Where(t => t.Id == id).ExecuteDeleteAsync(ct) == 0)
            return TypedResults.NotFound();

        cache.Clear();
        return TypedResults.NoContent();
    }

    private static async Task<Results<Ok<TodoItem>, NotFound>> Modify(
        int id, TodoDbContext db, TodoCache cache, Action<TodoItem> change, CancellationToken ct)
    {
        var todo = await db.Todos.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (todo is null)
            return TypedResults.NotFound();

        change(todo);
        todo.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        cache.Clear();
        return TypedResults.Ok(todo);
    }
}
