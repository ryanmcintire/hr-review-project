namespace Api;

public static class ReviewEndpoints
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/reviews/{employeeId:int}/{period:int}",
            (int employeeId, int period, IReviewStore store, ReviewPresenter presenter, HttpContext ctx, IUserStore users) =>
            {
                var user = ctx.CurrentUser(users);
                return Results.Ok(presenter.Build(store.Get(employeeId, period), employeeId, period, user));
            });

        app.MapGet("/reviews/{employeeId:int}/{period:int}/surveys",
            (int employeeId, int period, ICustomerSatisfactionSource surveys) =>
                Results.Ok(surveys.ForPeriod(employeeId, period).Select(s => new SurveyDto(s.Id, s.Rating, s.Voided))));

        app.MapPost("/reviews/{employeeId:int}/{period:int}/start",
            (int employeeId, int period, ReviewService service, ReviewPresenter presenter, HttpContext ctx, IUserStore users) =>
            {
                var user = ctx.CurrentUser(users);
                var review = service.Start(user, employeeId, period);
                return Results.Ok(presenter.Build(review, employeeId, period, user));
            });

        app.MapPut("/reviews/{employeeId:int}/{period:int}",
            (int employeeId, int period, SaveDraftRequest req, ReviewService service, ReviewPresenter presenter,
                HttpContext ctx, IUserStore users) =>
            {
                var user = ctx.CurrentUser(users);
                var ratings = req.Ratings.ToDictionary(
                    kv => kv.Key,
                    kv => new CriterionRating(kv.Value.Score, kv.Value.Justification));
                var review = service.SaveDraft(user, employeeId, period, ratings, req.OverallNote);
                return Results.Ok(presenter.Build(review, employeeId, period, user));
            });

        app.MapPost("/reviews/{employeeId:int}/{period:int}/submit",
            (int employeeId, int period, ReviewService service, ReviewPresenter presenter, HttpContext ctx, IUserStore users) =>
            {
                var user = ctx.CurrentUser(users);
                var review = service.Submit(user, employeeId, period);
                return Results.Ok(presenter.Build(review, employeeId, period, user));
            });

        app.MapPut("/reviews/{employeeId:int}/{period:int}/annotation",
            (int employeeId, int period, AnnotateRequest req, ReviewService service, ReviewPresenter presenter,
                HttpContext ctx, IUserStore users) =>
            {
                var user = ctx.CurrentUser(users);
                var review = service.Annotate(user, employeeId, period, req.Annotation);
                return Results.Ok(presenter.Build(review, employeeId, period, user));
            });

        app.MapPost("/reviews/{employeeId:int}/{period:int}/repull",
            (int employeeId, int period, ReviewService service, ReviewPresenter presenter, HttpContext ctx, IUserStore users) =>
            {
                var user = ctx.CurrentUser(users);
                var review = service.RePullSnapshot(user, employeeId, period);
                return Results.Ok(presenter.Build(review, employeeId, period, user));
            });

        app.MapPost("/surveys/{surveyId:int}/void",
            (int surveyId, ReviewService service, HttpContext ctx, IUserStore users) =>
            {
                var user = ctx.CurrentUser(users);
                service.VoidSurvey(user, surveyId);
                return Results.Ok();
            });
    }
}
