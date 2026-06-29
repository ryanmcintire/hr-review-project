namespace Api;

public static class AnalyticsEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/lowest-performers", (HttpContext ctx, IUserStore users, PermissionService permissions,
            IReviewStore reviews, TimeProvider clock) =>
        {
            var user = ctx.CurrentUser(users);
            if (!permissions.IsSkipLevel(user))
                throw new ForbiddenException("skip-level managers only");

            var period = Period.Current(clock.Today());
            var rows = permissions.Subtree(user.EmployeeId)
                .Select(e =>
                {
                    var submitted = reviews.ForEmployee(e.Id)
                        .Where(r => r.State == ReviewState.Submitted)
                        .Select(r => r.OverallScore)
                        .ToList();
                    double? score = submitted.Count > 0 ? submitted.Average() : null;

                    return new PerformerRow(e.Id, Present.FullName(e), e.Department, score);
                })
                .OrderBy(r => r.Score ?? double.MaxValue)
                .ToList();

            return Results.Ok(new LowestPerformersDto(period.Code, period.ToString(), rows));
        });

        app.MapGet("/scoring-config", (IScoringConfigStore config) => Results.Ok(Present.Config(config.Get())));

        app.MapPut("/scoring-config", (ScoringConfigDto dto, HttpContext ctx, IUserStore users, IScoringConfigStore config) =>
        {
            var user = ctx.CurrentUser(users);
            if (user.Role != UserRole.Admin)
                throw new ForbiddenException("admin only");

            config.Save(new ScoringConfig(
                dto.Criteria.Select(c => new Criterion(c.Key, c.Label, c.Weight)).ToList(),
                dto.CustomerSatisfactionWeight,
                dto.AbsenceWeight));

            return Results.Ok(Present.Config(config.Get()));
        });
    }
}
