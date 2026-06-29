using Application;
using Domain;
using Infrastructure;

namespace Api.Tests;

public class PermissionTests
{
    private static PermissionService BuildService()
    {
        var db = new InMemoryDatabase();
        db.Employees.AddRange(new[]
        {
            new Employee { Id = 1, ManagerId = null },
            new Employee { Id = 2, ManagerId = 1 },
            new Employee { Id = 3, ManagerId = 2 },
            new Employee { Id = 4, ManagerId = 3 },
            new Employee { Id = 5, ManagerId = 3 },
            new Employee { Id = 7, ManagerId = 2 },
            new Employee { Id = 8, ManagerId = 2 },
        });
        db.Delegations.Add(new Delegation { ManagerId = 3, EmployeeId = 7 });
        return new PermissionService(new InMemoryEmployeeSource(db));
    }

    private static User Manager(int employeeId) => new() { Role = UserRole.Manager, EmployeeId = employeeId };

    [Fact]
    public void Direct_manager_can_write()
    {
        Assert.True(BuildService().CanWriteReview(Manager(3), subjectEmployeeId: 4));
    }

    [Fact]
    public void Delegate_can_write()
    {
        Assert.True(BuildService().CanWriteReview(Manager(3), subjectEmployeeId: 7));
    }

    [Fact]
    public void Unrelated_manager_cannot_write()
    {
        Assert.False(BuildService().CanWriteReview(Manager(3), subjectEmployeeId: 8));
    }

    [Fact]
    public void Admin_does_not_write_reviews()
    {
        var admin = new User { Role = UserRole.Admin, EmployeeId = 1 };

        Assert.False(BuildService().CanWriteReview(admin, subjectEmployeeId: 4));
    }

    [Fact]
    public void Skip_level_is_a_manager_of_managers()
    {
        var service = BuildService();

        Assert.True(service.IsSkipLevel(Manager(2)));
        Assert.False(service.IsSkipLevel(Manager(3)));
    }

    [Fact]
    public void Subtree_is_the_transitive_reports()
    {
        var subtree = BuildService().Subtree(2).Select(e => e.Id).ToHashSet();

        Assert.Equal(new HashSet<int> { 3, 4, 5, 7, 8 }, subtree);
    }
}
