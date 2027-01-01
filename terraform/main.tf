terraform {
  required_version = ">= 1.0"

  required_providers {
    docker = {
      source  = "kreuzwerker/docker"
      version = "~> 3.0"
    }
  }
}

variable "docker_context" {
  description = "Docker context to use. List yours with `docker context ls`."
  type        = string
  default     = "colima"
}

variable "host_port" {
  description = "Port on this computer for the API. The default leaves 5054 free for `dotnet run`."
  type        = number
  default     = 8080
}

variable "environment" {
  description = "ASP.NET Core environment. Development also serves /openapi/v1.json."
  type        = string
  default     = "Development"
}

provider "docker" {
  context = var.docker_context
}

locals {
  app_dir = abspath("${path.module}/..")

  # Files that go into the image. Keep in step with .dockerignore.
  source_files = setunion(
    fileset(local.app_dir, "{Caching,Data,Endpoints,Middleware,Models,Validation}/**"),
    fileset(local.app_dir, "{Dockerfile,.dockerignore,Program.cs,TodoApi.csproj,global.json,appsettings.Development.json}"),
  )
}

resource "docker_image" "todo_api" {
  name = "todo-api:local"

  build {
    context = local.app_dir
  }

  # Rebuild when any source file changes.
  triggers = {
    source = sha256(join("", [for f in local.source_files : "${f}:${filesha256("${local.app_dir}/${f}")}"]))
  }
}

# Holds todos.db, so the data survives when the container is replaced.
resource "docker_volume" "data" {
  name = "todo-api-data"
}

resource "docker_container" "todo_api" {
  name    = "todo-api"
  image   = docker_image.todo_api.image_id
  restart = "unless-stopped"
  env     = ["ASPNETCORE_ENVIRONMENT=${var.environment}"]

  # Reachable from this computer only.
  ports {
    internal = 8080
    external = var.host_port
    ip       = "127.0.0.1"
  }

  volumes {
    volume_name    = docker_volume.data.name
    container_path = "/data"
  }
}

output "url" {
  value = "http://localhost:${var.host_port}/api/todos"
}
