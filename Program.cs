using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TodoApi.Caching;
using TodoApi.Data;
using TodoApi.Endpoints;
using TodoApi.Middleware;
using TodoApi.Validation;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddValidatorsFromAssemblyContaining<CreateTodoRequestValidator>();
builder.Services.AddProblemDetails();
builder.Services.AddDbContext<TodoDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Todos")));
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<TodoCache>();

// Read and write enums by name ("InProgress") and reject raw numbers.
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false)));

var app = builder.Build();

// Creates the database on first run. Switch to EF Core migrations once the schema starts changing.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<TodoDbContext>().Database.EnsureCreated();
}

// Keep first so that errors and redirects from later middleware also get the headers.
app.UseMiddleware<AiAgentHeaderMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    app.UseExceptionHandler();
    app.UseHttpsRedirection();
}

app.UseStatusCodePages();
app.MapTodoEndpoints();

app.Run();
