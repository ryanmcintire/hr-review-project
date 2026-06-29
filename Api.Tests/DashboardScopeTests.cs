using System.Net.Http.Json;
using System.Text.Json;
using Domain;
using Infrastructure;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace Api.Tests;

public class DashboardScopeTests
{
    private static InMemoryDatabase Seed(WebApplicationFactory<Program> factory)
        => factory.Services.GetRequiredService<InMemoryDatabase>();

    private static async Task<HttpClient> SignIn(WebApplicationFactory<Program> factory, User user)
    {
        var client = factory.CreateClient();
        await client.PostAsJsonAsync("/api/auth/login", new { username = user.Username, password = user.Password });
        return client;
    }

    private static async Task<HashSet<int>> ListedIds(HttpClient client, string query)
    {
        var rows = await client.GetFromJsonAsync<JsonElement>($"/api/employees{query}");
        return rows.EnumerateArray().Select(e => e.GetProperty("id").GetInt32()).ToHashSet();
    }

    [Fact]
    public async Task Manager_dashboard_lists_only_reports_and_delegates()
    {
        using var factory = new WebApplicationFactory<Program>();
        var db = Seed(factory);
        var manager = db.Users.First(u => db.Delegations.Any(d => d.ManagerId == u.EmployeeId));
        var delegated = db.Delegations.Where(d => d.ManagerId == manager.EmployeeId).Select(d => d.EmployeeId).ToHashSet();
        var expected = db.Employees
            .Where(e => e.ManagerId == manager.EmployeeId || delegated.Contains(e.Id))
            .Select(e => e.Id)
            .ToHashSet();

        var client = await SignIn(factory, manager);
        var listed = await ListedIds(client, "");

        Assert.Equal(expected, listed);
        Assert.True(delegated.IsSubsetOf(listed));
    }

    [Fact]
    public async Task Search_finds_employees_outside_the_managers_reports()
    {
        using var factory = new WebApplicationFactory<Program>();
        var db = Seed(factory);
        var manager = db.Users.First(u => db.Delegations.Any(d => d.ManagerId == u.EmployeeId));
        var delegated = db.Delegations.Where(d => d.ManagerId == manager.EmployeeId).Select(d => d.EmployeeId).ToHashSet();
        var outside = db.Employees.First(e => e.ManagerId != manager.EmployeeId && !delegated.Contains(e.Id));

        var client = await SignIn(factory, manager);
        var found = await ListedIds(client, $"?search={outside.Id}");

        Assert.Contains(outside.Id, found);
    }

    [Fact]
    public async Task Admin_dashboard_lists_everyone()
    {
        using var factory = new WebApplicationFactory<Program>();
        var db = Seed(factory);
        var admin = db.Users.First(u => u.Role == UserRole.Admin);

        var client = await SignIn(factory, admin);
        var listed = await ListedIds(client, "");

        Assert.Equal(db.Employees.Count, listed.Count);
    }
}
