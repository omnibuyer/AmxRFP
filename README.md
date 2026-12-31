# TodoApi

A .NET 10 minimal API for managing todo items, stored in SQLite through EF Core.

## Setup

### 1. Install the .NET 10 SDK

Download it from <https://dotnet.microsoft.com/download/dotnet/10.0>, or on macOS with Homebrew:

```sh
brew install dotnet@10
export PATH="$(brew --prefix dotnet@10)/bin:$PATH"   # once per terminal session
```

`global.json` requires SDK 10.0.405 or a later 10.0 release. Check yours with `dotnet --list-sdks`.

### 2. Clone the repository

```sh
git clone https://github.com/omnibuyer/AmxRFP.git
cd AmxRFP
```

### 3. Create `appsettings.json`

This file is not in the repository, and the app needs its connection string to start. Create it in the project root:

```json
{
  "ConnectionStrings": {
    "Todos": "Data Source=todos.db"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```

### 4. Run

```sh
dotnet run
```

The API listens on <http://localhost:5054>. The `todos.db` database is created on first run. Press Ctrl+C to stop.

Check that it works:

```sh
curl http://localhost:5054/api/todos
```

A new database returns `[]`. The root URL (`/`) returns 404 because there is no web page.

## Endpoints

| Method | Path | Description |
|---|---|---|
| GET | `/api/todos` | List items; filter with `?status=` and `?priority=` |
| GET | `/api/todos/{id}` | Get one item |
| POST | `/api/todos` | Create an item |
| PUT | `/api/todos/{id}` | Replace an item |
| PATCH | `/api/todos/{id}/status` | Change the status |
| PATCH | `/api/todos/{id}/priority` | Change the priority |
| DELETE | `/api/todos/{id}` | Delete an item |

- **Status:** `Pending`, `InProgress`, `Completed`, `Cancelled`
- **Priority:** `Low`, `Medium`, `High`, `Urgent`

Example:

```sh
curl -X POST http://localhost:5054/api/todos \
  -H "Content-Type: application/json" \
  -d '{"title": "Write the report", "priority": "High", "dueDate": "2027-01-15"}'
```

`TodoApi.http` has a sample request for each endpoint. In Development, the OpenAPI document is at <http://localhost:5054/openapi/v1.json>.
