namespace TodoApi.Middleware;

/// <summary>Adds the <c>AI-Agent: ClaudeCode</c> header to every response.</summary>
public class AiAgentHeaderMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        // Set as the response starts, because the exception handlers clear headers set earlier.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["AI-Agent"] = "ClaudeCode";
            return Task.CompletedTask;
        });

        return next(context);
    }
}
