namespace Eqlio.Api.Accounts;

/// <summary>
/// Refuses requests that may change something (any method but GET, HEAD and OPTIONS) when they are signed
/// with a read-only API token.
/// </summary>
public class TokenScopeFilter : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var method = context.HttpContext.Request.Method;
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method)
            || !context.HttpContext.User.IsReadOnlyToken())
        {
            return await next(context);
        }

        return Results.Problem(
            title: "This API token is read-only; it cannot be used to make changes.",
            statusCode: StatusCodes.Status403Forbidden);
    }
}
