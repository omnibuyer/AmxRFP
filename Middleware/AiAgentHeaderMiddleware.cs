namespace TodoApi.Middleware;

/// <summary>Adds the <c>AI-Agent: ClaudeCode</c> and <c>X-Powered-By: Claude-AI-Agent</c> headers to every response.</summary>
public class AiAgentHeaderMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        // Set as the response starts, because the exception handlers clear headers set earlier.
        context.Response.OnStarting(() =>
        {
            context.Response.Headers["AI-Agent"] = "ClaudeCode";
            context.Response.Headers.XPoweredBy = "Claude-AI-Agent";
            return Task.CompletedTask;
        });

        return next(context);
    }
}
