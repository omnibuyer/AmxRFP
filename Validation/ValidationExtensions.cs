using FluentValidation;

namespace TodoApi.Validation;

public static class ValidationExtensions
{
    /// <summary>Runs the registered <see cref="IValidator{T}"/> before the handler and returns a 400 if it fails.</summary>
    public static RouteHandlerBuilder WithRequestValidation<TRequest>(this RouteHandlerBuilder builder) =>
        builder
            .AddEndpointFilter(async (context, next) =>
            {
                var request = context.Arguments.OfType<TRequest>().Single();
                var validator = context.HttpContext.RequestServices.GetRequiredService<IValidator<TRequest>>();
                var result = await validator.ValidateAsync(request, context.HttpContext.RequestAborted);

                return result.IsValid
                    ? await next(context)
                    : TypedResults.ValidationProblem(result.ToDictionary());
            })
            .ProducesValidationProblem();
}
