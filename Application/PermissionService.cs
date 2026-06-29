namespace Application;

public class PermissionService
{
    private readonly IEmployeeSource _employees;

    public PermissionService(IEmployeeSource employees) => _employees = employees;

    public bool CanRead(User user) => user.Role is UserRole.Manager or UserRole.Admin;

    public bool CanWriteReview(User user, int subjectEmployeeId)
    {
        if (user.Role != UserRole.Manager) return false;
        return IsDirectManager(user.EmployeeId, subjectEmployeeId)
            || IsDelegate(user.EmployeeId, subjectEmployeeId);
    }

    public bool IsDirectManager(int managerEmployeeId, int subjectEmployeeId)
        => _employees.Get(subjectEmployeeId)?.ManagerId == managerEmployeeId;

    public bool IsDelegate(int managerEmployeeId, int subjectEmployeeId)
        => _employees.Delegations().Any(d => d.ManagerId == managerEmployeeId && d.EmployeeId == subjectEmployeeId);

    public bool IsSkipLevel(User user)
    {
        if (user.Role != UserRole.Manager) return false;
        var all = _employees.All();
        var directReports = all.Where(e => e.ManagerId == user.EmployeeId).Select(e => e.Id).ToHashSet();
        return directReports.Count > 0 && all.Any(e => e.ManagerId is int m && directReports.Contains(m));
    }

    public IReadOnlyList<Employee> Reviewable(int managerEmployeeId)
    {
        var delegated = _employees.Delegations()
            .Where(d => d.ManagerId == managerEmployeeId)
            .Select(d => d.EmployeeId)
            .ToHashSet();
        return _employees.All()
            .Where(e => e.ManagerId == managerEmployeeId || delegated.Contains(e.Id))
            .ToList();
    }

    public IReadOnlyList<Employee> Subtree(int managerEmployeeId)
    {
        var byManager = _employees.All().ToLookup(e => e.ManagerId);
        var result = new List<Employee>();
        var queue = new Queue<int>();
        queue.Enqueue(managerEmployeeId);
        while (queue.Count > 0)
        {
            foreach (var report in byManager[queue.Dequeue()])
            {
                result.Add(report);
                queue.Enqueue(report.Id);
            }
        }
        return result;
    }
}
