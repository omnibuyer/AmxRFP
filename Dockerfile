FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore in its own layer so that code changes do not download packages again.
COPY global.json TodoApi.csproj ./
RUN dotnet restore

COPY . .
RUN dotnet publish --no-restore -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .

# A new named volume mounted at /data copies this ownership, so the non-root user can write to it.
RUN mkdir /data && chown "$APP_UID" /data

# appsettings.json is not in the repository or the image, so set the connection string here.
ENV ConnectionStrings__Todos="Data Source=/data/todos.db"

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "TodoApi.dll"]
