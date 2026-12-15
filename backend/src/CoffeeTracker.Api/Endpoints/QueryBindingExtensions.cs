namespace CoffeeTracker.Api.Endpoints;

internal static class QueryBindingExtensions
{
    public static RouteHandlerBuilder WithQueryBindingProblem(this RouteHandlerBuilder endpoint, string hint) =>
        endpoint.AddEndpointFilter((context, next) =>
        {
            var http = context.HttpContext;
            if (http.Response.StatusCode != StatusCodes.Status400BadRequest)
            {
                return next(context);
            }

            return ValueTask.FromResult<object?>(TypedResults.ValidationProblem(
                new Dictionary<string, string[]> { ["query"] = [hint] },
                title: "Validation failed.",
                extensions: new Dictionary<string, object?> { ["traceId"] = http.TraceIdentifier }));
        });
}
