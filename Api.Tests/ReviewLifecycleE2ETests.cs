using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;

namespace Api.Tests;

public class ReviewLifecycleE2ETests
{
    private static WebApplicationFactory<Program> Factory(FakeTimeProvider clock)
        => new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(clock);
            }));

    [Fact]
    public async Task Start_fill_submit_then_lock_after_cutoff()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 7, 25, 0, 0, 0, TimeSpan.Zero));
        using var factory = Factory(clock);
        var client = factory.CreateClient();

        const int employeeId = 12;
        var period = Period.Current(new DateOnly(2026, 7, 25)).Code;

        var manager = ManagerOf(factory, employeeId);
        var login = await client.PostAsJsonAsync("/api/auth/login", new { username = manager.Username, password = manager.Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var started = await client.PostAsync($"/api/reviews/{employeeId}/{period}/start", null);
        Assert.Equal(HttpStatusCode.OK, started.StatusCode);
        Assert.Equal("Draft", await Field(started, "state"));

        var config = await client.GetFromJsonAsync<JsonElement>("/api/scoring-config");
        var ratings = config.GetProperty("criteria").EnumerateArray()
            .ToDictionary(c => c.GetProperty("key").GetString()!, _ => new { score = 4, justification = "solid work" });

        var saved = await client.PutAsJsonAsync($"/api/reviews/{employeeId}/{period}",
            new { ratings, overallNote = "a good period" });
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        var submitted = await client.PostAsync($"/api/reviews/{employeeId}/{period}/submit", null);
        Assert.Equal(HttpStatusCode.OK, submitted.StatusCode);
        var submittedDoc = await Read(submitted);
        Assert.Equal("Submitted", submittedDoc.GetProperty("state").GetString());
        var pinnedScore = submittedDoc.GetProperty("overallScore").GetDouble();
        Assert.True(pinnedScore > 0);

        clock.SetUtcNow(new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero));

        var afterCutoff = await client.GetFromJsonAsync<JsonElement>($"/api/reviews/{employeeId}/{period}");
        Assert.Equal("Submitted", afterCutoff.GetProperty("state").GetString());
        Assert.Equal("Submitted", afterCutoff.GetProperty("status").GetString());
        Assert.False(afterCutoff.GetProperty("editable").GetBoolean());
        Assert.Equal(pinnedScore, afterCutoff.GetProperty("overallScore").GetDouble());

        var editAttempt = await client.PutAsJsonAsync($"/api/reviews/{employeeId}/{period}",
            new { ratings, overallNote = "tampering" });
        Assert.Equal(HttpStatusCode.Forbidden, editAttempt.StatusCode);
    }

    [Fact]
    public async Task Unstarted_review_locks_itself_after_cutoff()
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 8, 1, 0, 0, 0, TimeSpan.Zero));
        using var factory = Factory(clock);
        var client = factory.CreateClient();

        var manager = ManagerOf(factory, 12);
        await client.PostAsJsonAsync("/api/auth/login", new { username = manager.Username, password = manager.Password });
        var period = Period.Current(new DateOnly(2026, 7, 10)).Code;

        var review = await client.GetFromJsonAsync<JsonElement>($"/api/reviews/12/{period}");
        Assert.Equal("Locked", review.GetProperty("status").GetString());

        var start = await client.PostAsync($"/api/reviews/12/{period}/start", null);
        Assert.Equal(HttpStatusCode.Forbidden, start.StatusCode);
    }

    [Fact]
    public async Task FakeNow_configuration_drives_the_current_period()
    {
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, config) =>
                config.AddInMemoryCollection(new Dictionary<string, string?> { ["FakeNow"] = "2026-07-15" })));
        var client = factory.CreateClient();

        var manager = ManagerOf(factory, 12);
        await client.PostAsJsonAsync("/api/auth/login", new { username = manager.Username, password = manager.Password });

        var detail = await client.GetFromJsonAsync<JsonElement>("/api/employees/12");
        Assert.Equal(Period.FromYearHalf(2026, 1).Code, detail.GetProperty("currentPeriod").GetInt32());
    }

    private static User ManagerOf(WebApplicationFactory<Program> factory, int employeeId)
    {
        var db = factory.Services.GetRequiredService<InMemoryDatabase>();
        var managerId = db.Employees.First(e => e.Id == employeeId).ManagerId;
        return db.Users.First(u => u.EmployeeId == managerId);
    }

    private static async Task<JsonElement> Read(HttpResponseMessage response)
        => JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());

    private static async Task<string?> Field(HttpResponseMessage response, string name)
        => (await Read(response)).GetProperty(name).GetString();
}
