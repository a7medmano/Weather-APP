using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Weather.Api.Infrastructure;

/// <summary>
/// Every failure leaves as an RFC 9457 problem document with a trace id, so a client never has to
/// guess at an empty body, and HEAD answers like GET with the body dropped.
/// </summary>
public static class ErrorHandling
{
    public static IServiceCollection AddProblemResponses(this IServiceCollection services)
    {
        services.AddProblemDetails(options => options.CustomizeProblemDetails = ctx =>
        {
            ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier;
            ctx.ProblemDetails.Instance ??= ctx.HttpContext.Request.Path;
        });
        return services;
    }

    public static WebApplication UseProblemResponses(this WebApplication app)
    {
        // HEAD is a GET whose body is thrown away. Uptime checkers and link previews send it, and a
        // 405 with "Allow: GET" breaks them, so route it as a GET and drop the bytes.
        app.Use(async (ctx, next) =>
        {
            if (!HttpMethods.IsHead(ctx.Request.Method))
            {
                await next();
                return;
            }
            ctx.Request.Method = HttpMethods.Get;
            var body = ctx.Response.Body;
            ctx.Response.Body = Stream.Null;
            try { await next(); } finally { ctx.Response.Body = body; }
        });

        // A control character in the path or query is a client mistake. Letting it reach a Postgres
        // text comparison turns it into a 500, so it is refused here, before routing.
        app.Use(async (ctx, next) =>
        {
            if (RequestHasControl(ctx))
            {
                await WriteProblem(ctx, StatusCodes.Status400BadRequest, "Bad request",
                    "The request contains a control character. Remove it and try again.");
                return;
            }
            await next();
        });

        app.UseExceptionHandler();
        app.UseStatusCodePages(async statusCtx =>
        {
            var ctx = statusCtx.HttpContext;
            if (ctx.Response.HasStarted || ctx.Response.ContentLength > 0) return;
            var status = ctx.Response.StatusCode;
            await WriteProblem(ctx, status, Title(status), Detail(ctx, status));
        });
        return app;
    }

    private static bool RequestHasControl(HttpContext ctx)
    {
        if (HasControl(ctx.Request.Path.Value)) return true;
        try
        {
            foreach (var pair in ctx.Request.Query)
            {
                if (HasControl(pair.Key)) return true;
                foreach (var value in pair.Value)
                    if (HasControl(value)) return true;
            }
        }
        catch (Exception)
        {
            return true;
        }
        return false;
    }

    private static bool HasControl(string? value)
    {
        if (string.IsNullOrEmpty(value)) return false;
        foreach (var ch in value)
            if (ch < 0x20 || ch == 0x7f) return true;
        return false;
    }

    private static string Title(int status) => status switch
    {
        400 => "Bad request",
        401 => "Unauthorized",
        403 => "Forbidden",
        404 => "Not found",
        405 => "Method not allowed",
        409 => "Conflict",
        415 => "Unsupported media type",
        429 => "Too many requests",
        >= 500 => "The server could not handle the request",
        _ => "The request could not be handled"
    };

    private static string Detail(HttpContext ctx, int status) => status switch
    {
        404 => $"No endpoint matches {ctx.Request.Method} {ctx.Request.Path}.",
        405 => $"The method {ctx.Request.Method} is not allowed on {ctx.Request.Path}.",
        401 => "This request needs a valid sign-in token.",
        429 => "Too many requests. Wait a moment and try again.",
        >= 500 => "Something went wrong on our side. Quote the traceId when you report it.",
        _ => $"The request finished with status {status}."
    };

    public static async Task WriteProblem(HttpContext ctx, int status, string title, string detail,
        IDictionary<string, string>? errors = null)
    {
        ctx.Response.StatusCode = status;
        var problem = new ProblemDetails { Status = status, Title = title, Detail = detail };
        if (errors is not null)
            problem.Extensions["errors"] = errors.ToDictionary(pair => pair.Key, pair => new[] { pair.Value });
        await ctx.RequestServices.GetRequiredService<IProblemDetailsService>().WriteAsync(new ProblemDetailsContext
        {
            HttpContext = ctx,
            ProblemDetails = problem
        });
    }
}
