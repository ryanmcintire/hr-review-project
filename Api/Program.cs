using System.Globalization;
using Api;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton(sp => Clock(sp.GetRequiredService<IConfiguration>()));
builder.Services.AddSingleton(sp => Seeder.Build(sp.GetRequiredService<TimeProvider>()));
builder.Services.AddSingleton<IEmployeeSource>(sp => new InMemoryEmployeeSource(sp.GetRequiredService<InMemoryDatabase>()));
builder.Services.AddSingleton<ICustomerSatisfactionSource>(sp => new InMemoryCustomerSatisfactionSource(sp.GetRequiredService<InMemoryDatabase>()));
builder.Services.AddSingleton<IAttendanceSource>(sp => new InMemoryAttendanceSource(sp.GetRequiredService<InMemoryDatabase>()));
builder.Services.AddSingleton<IReviewStore>(sp => new InMemoryReviewStore(sp.GetRequiredService<InMemoryDatabase>()));
builder.Services.AddSingleton<IUserStore>(sp => new InMemoryUserStore(sp.GetRequiredService<InMemoryDatabase>()));
builder.Services.AddSingleton<IScoringConfigStore>(sp => new InMemoryScoringConfigStore(sp.GetRequiredService<InMemoryDatabase>()));
builder.Services.AddSingleton<PermissionService>();
builder.Services.AddSingleton<ReviewService>();
builder.Services.AddSingleton<ReviewPresenter>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "auth";
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
        options.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
    });
builder.Services.AddAuthorization();

if (args.Contains("seed"))
{
    var seeded = Seeder.Build(Clock(builder.Configuration));
    Console.WriteLine($"seeded: {seeded.Employees.Count} employees, {seeded.Users.Count} users, " +
        $"{seeded.Reviews.Count} reviews, {seeded.Surveys.Count} surveys, {seeded.Delegations.Count} delegations");
    return;
}

var app = builder.Build();

app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));

AuthEndpoints.Map(app);

var api = app.MapGroup("/api").RequireAuthorization();
EmployeeEndpoints.Map(api);
ReviewEndpoints.Map(api);
AnalyticsEndpoints.Map(api);

app.Run();

static TimeProvider Clock(IConfiguration config)
{
    var fakeNow = config["FakeNow"];
    if (!string.IsNullOrWhiteSpace(fakeNow)
        && DateTimeOffset.TryParse(fakeNow, CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var when))
        return new FixedTimeProvider(when);
    return TimeProvider.System;
}

public partial class Program { }
