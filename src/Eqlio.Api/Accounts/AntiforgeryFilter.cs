using Microsoft.AspNetCore.Antiforgery;

namespace Eqlio.Api.Accounts;

/// <summary>
/// Rejects state-changing requests that do not carry a valid request token in the
/// <c>X-XSRF-TOKEN</c> header, matching the antiforgery cookie. Requests signed with an API token are exempt:
/// a browser never adds that header by itself, so such a request cannot be forged from another site.
/// </summary>
public class AntiforgeryFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var method = context.HttpContext.Request.Method;
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method)
            || context.HttpContext.User.TokenId() is not null)
        {
            return await next(context);
        }

        try
        {
            await antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.Problem(
                title: "The request token is missing or invalid. Reload the page and try again.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        return await next(context);
    }
}
