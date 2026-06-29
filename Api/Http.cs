namespace Api;

public static class HttpExtensions
{
    public static User CurrentUser(this HttpContext ctx, IUserStore users)
    {
        var claim = ctx.User.FindFirst("employeeId")?.Value;
        if (claim is null || !int.TryParse(claim, out var employeeId))
            throw new ForbiddenException("not authenticated");
        return users.GetByEmployeeId(employeeId) ?? throw new ForbiddenException("unknown user");
    }

    public static DateOnly Today(this TimeProvider clock)
        => DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
}

public record ErrorBody(string Code, string Message, IReadOnlyDictionary<string, string>? Fields);

public class ErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;

    public ErrorHandlingMiddleware(RequestDelegate next) => _next = next;

    public async Task Invoke(HttpContext ctx)
    {
        try
        {
            await _next(ctx);
        }
        catch (AppException ex)
        {
            ctx.Response.StatusCode = ex.Status;
            await ctx.Response.WriteAsJsonAsync(new ErrorBody(ex.Code, ex.Message, ex.Fields));
        }
    }
}
