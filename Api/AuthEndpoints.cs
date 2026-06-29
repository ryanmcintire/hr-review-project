using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Api;

public static class AuthEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth");

        group.MapPost("/login", async (LoginRequest req, HttpContext ctx, IUserStore users, IEmployeeSource employees) =>
        {
            var user = users.FindByUsername(req.Username);
            if (user is null || user.Password != req.Password)
                return Results.Json(new ErrorBody("invalid_credentials", "invalid username or password", null), statusCode: 401);

            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, user.Username),
                new("employeeId", user.EmployeeId.ToString()),
                new(ClaimTypes.Role, user.Role.ToString()),
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            return Results.Ok(Present.CurrentUser(user, employees.Get(user.EmployeeId)));
        });

        group.MapPost("/logout", async (HttpContext ctx) =>
        {
            await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.Ok();
        });

        group.MapGet("/me", (HttpContext ctx, IUserStore users, IEmployeeSource employees) =>
        {
            var user = ctx.CurrentUser(users);
            return Results.Ok(Present.CurrentUser(user, employees.Get(user.EmployeeId)));
        }).RequireAuthorization();
    }
}
