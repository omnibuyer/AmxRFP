# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

.NET 10 minimal API for todo items, backed by SQLite through EF Core.

## Commands

`global.json` pins SDK 10, but the default `dotnet` on this machine is version 11 and fails in this folder. Put SDK 10 first on `PATH` in every new shell:

```sh
export PATH="/opt/homebrew/opt/dotnet@10/bin:$PATH"
```

Then, from this directory:

```sh
dotnet build
dotnet run                           # http://localhost:5054, Development environment
dotnet format --verify-no-changes    # check formatting; drop the flag to fix
```

There is no test project. `TodoApi.http` has a sample request for each endpoint. `/` returns 404 by design; use `/api/todos`, or `/openapi/v1.json` (Development only).

## Architecture

`Program.cs` wires up services, builds the middleware pipeline and calls `MapTodoEndpoints()`. The pipeline order is `AiAgentHeaderMiddleware`, then exception handling and HTTPS redirection (outside Development only), then status code pages, then the endpoints. Custom middleware goes in `Middleware/`. All routes and handlers are in `Endpoints/TodoEndpoints.cs`, and handlers use `TodoDbContext` directly, with no service or repository layer. For POST, PUT and PATCH, an endpoint filter (`Validation/ValidationExtensions.cs`) runs the request's FluentValidation validator first and returns a 400 validation problem if it fails, so handlers can assume a valid request.

- **Schema changes:** the database is created by `EnsureCreated()` at startup, not by migrations. It does nothing when `todos.db` already has tables, so a model change does not reach an existing database. Either delete `todos.db` (this loses the local data) or move to EF Core migrations.
- **Status and `CompletedAt`:** `TodoItem.Status` has a private setter. Change it through `SetStatus()`, which keeps `CompletedAt` in step.
- **Updates:** PUT and both PATCH handlers go through the `Modify` helper, which handles the 404, sets `UpdatedAt`, saves and clears the cache. Use it for new update endpoints.
- **Caching:** both GET handlers read through `Caching/TodoCache.cs` (a singleton over `IMemoryCache`). Any new write must call `cache.Clear()` after saving. Entries last at most 5 minutes, so edits made to `todos.db` outside the app can take that long to appear. Cached entities are shared between requests: never modify them.
- **Enums:** JSON uses enum names and rejects numbers, but the database stores integers. Reordering or inserting members of `TodoStatus` or `TodoPriority` changes the meaning of existing rows, and `TodoPriority` order is also the list sort order.
- **Validation:** all request bodies are validated with FluentValidation. Validators in `Validation/TodoRequestValidators.cs` are registered by assembly scan, but only run on endpoints that call `.WithRequestValidation<TRequest>()`. Data annotations on request records are not enforced, because `AddValidation()` is not registered. Required enums are declared nullable so that a missing value fails validation instead of defaulting to the first member. Length limits are repeated in `TodoDbContext`, so change both.
- **Response headers:** `Middleware/AiAgentHeaderMiddleware.cs` adds `AI-Agent: ClaudeCode` and `X-Powered-By: Claude-AI-Agent` to every response. Keep it first in the pipeline so that errors and redirects also get the headers. It sets them in `Response.OnStarting`, because the exception handlers clear headers set earlier.
- **Docker and Terraform:** `terraform/main.tf` builds the `Dockerfile` and runs it on port 8080, with SQLite in the `todo-api-data` volume (`terraform destroy` deletes it). `.dockerignore` is an allowlist: add any new source folder there and to `source_files` in `main.tf`, or it is left out of the image or does not trigger a rebuild. The Docker provider stays on 3.x because 4.x fails with the Terraform 1.0.7 on this machine.
- **Dates:** `DateTime` values are UTC. A converter in `TodoDbContext` restores `DateTimeKind.Utc` on read, because SQLite does not store it. `DueDate` is a `DateOnly`.
