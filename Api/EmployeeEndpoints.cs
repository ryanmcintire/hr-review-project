namespace Api;

public static class EmployeeEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/employees", (string? department, string? search, HttpContext ctx, IUserStore users,
            PermissionService permissions, IEmployeeSource employees) =>
        {
            var user = ctx.CurrentUser(users);
            var term = search?.Trim();
            var scoped = string.IsNullOrEmpty(term) && user.Role == UserRole.Manager;

            var list = (scoped ? permissions.Reviewable(user.EmployeeId) : employees.All()).AsEnumerable();

            if (!string.IsNullOrWhiteSpace(department))
                list = list.Where(e => e.Department == department);

            if (!string.IsNullOrEmpty(term))
            {
                list = list.Where(e =>
                    e.FirstName.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || e.LastName.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || e.Id.ToString() == term);
            }

            return Results.Ok(list.Select(Present.Summary));
        });

        app.MapGet("/departments", (IEmployeeSource employees) =>
            Results.Ok(employees.All().Select(e => e.Department).Distinct().OrderBy(d => d)));

        app.MapGet("/employees/{id:int}", (int id, IEmployeeSource employees, IReviewStore reviews,
            ReviewService service, TimeProvider clock) =>
        {
            var employee = employees.Get(id) ?? throw new NotFoundException("employee not found");
            var past = reviews.ForEmployee(id)
                .Select(r => new ReviewSummary(r.Period, Period.Of(r.Period).ToString(),
                    r.State.ToString(), service.StatusOf(r).ToString(), r.OverallScore))
                .ToList();

            return Results.Ok(new EmployeeDetail(Present.Summary(employee), Period.Current(clock.Today()).Code, past));
        });
    }
}
