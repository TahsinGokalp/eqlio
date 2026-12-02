using Microsoft.AspNetCore.Antiforgery;

namespace Eqlio.Api.Accounts;

/// <summary>
/// Rejects state-changing requests that do not carry a valid request token in the
/// <c>X-XSRF-TOKEN</c> header, matching the antiforgery cookie.
/// </summary>
public class AntiforgeryFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var method = context.HttpContext.Request.Method;
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method))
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
