namespace Application;

public class ReviewService
{
    private readonly IReviewStore _reviews;
    private readonly ICustomerSatisfactionSource _surveys;
    private readonly IAttendanceSource _attendance;
    private readonly IScoringConfigStore _config;
    private readonly PermissionService _permissions;
    private readonly TimeProvider _clock;

    public ReviewService(
        IReviewStore reviews,
        ICustomerSatisfactionSource surveys,
        IAttendanceSource attendance,
        IScoringConfigStore config,
        PermissionService permissions,
        TimeProvider clock)
    {
        _reviews = reviews;
        _surveys = surveys;
        _attendance = attendance;
        _config = config;
        _permissions = permissions;
        _clock = clock;
    }

    public ReviewStatus StatusOf(Review review)
        => Deadline.Status(Period.Of(review.Period).End, Today(), review.State);

    public double? CustomerAggregate(int employeeId, int period)
        => SurveyAggregate.Average(_surveys.ForPeriod(employeeId, period));

    public double? ScorePreview(Review review)
    {
        var input = new ScoreInput(
            review.CriterionRatings.ToDictionary(kv => kv.Key, kv => kv.Value.Score),
            CustomerAggregate(review.EmployeeId, review.Period),
            _attendance.UnexcusedAbsences(review.EmployeeId, review.Period));
        return Scoring.Score(_config.Get(), input);
    }

    public Review Start(User user, int employeeId, int period)
    {
        if (!_permissions.CanWriteReview(user, employeeId))
            throw new ForbiddenException("not allowed to write this review");

        var existing = _reviews.Get(employeeId, period);
        if (existing is { State: ReviewState.Submitted })
            throw new ForbiddenException("review already submitted");
        if (!Deadline.IsEditable(Period.Of(period).End, Today(), existing?.State ?? ReviewState.NotStarted))
            throw new ForbiddenException("review period is locked");

        var now = _clock.GetUtcNow();
        var review = existing ?? new Review { EmployeeId = employeeId, Period = period, CreatedAt = now };
        var isNew = existing is null;

        review.ManagerId = user.EmployeeId;
        review.State = ReviewState.Draft;
        review.UpdatedAt = now;
        Snapshot(review);

        if (isNew)
        {
            review.ChangeLog.Add(new ChangeLogEntry(now, user.EmployeeId, "created"));
            _reviews.Add(review);
        }
        review.ChangeLog.Add(new ChangeLogEntry(now, user.EmployeeId, "started"));
        _reviews.Update(review);
        return review;
    }

    public Review SaveDraft(User user, int employeeId, int period,
        IReadOnlyDictionary<string, CriterionRating> ratings, string? overallNote)
    {
        var review = RequireWritable(user, employeeId, period);
        var config = _config.Get();

        var errors = new Dictionary<string, string>();
        foreach (var (key, rating) in ratings)
        {
            if (config.Criteria.All(c => c.Key != key)) errors[key] = "unknown criterion";
            else ValidateRating(key, rating, errors);
        }
        if (errors.Count > 0) throw new ValidationException("invalid ratings", errors);

        foreach (var (key, rating) in ratings) review.CriterionRatings[key] = rating;
        review.OverallNote = overallNote;
        Touch(review);
        _reviews.Update(review);
        return review;
    }

    public Review Submit(User user, int employeeId, int period)
    {
        var review = RequireWritable(user, employeeId, period);
        var config = _config.Get();

        var errors = new Dictionary<string, string>();
        foreach (var criterion in config.Criteria)
        {
            if (!review.CriterionRatings.TryGetValue(criterion.Key, out var rating))
                errors[criterion.Key] = "rating required";
            else
                ValidateRating(criterion.Key, rating, errors);
        }
        if (errors.Count > 0) throw new ValidationException("review incomplete", errors);

        var now = _clock.GetUtcNow();
        Snapshot(review);
        var input = new ScoreInput(
            review.CriterionRatings.ToDictionary(kv => kv.Key, kv => kv.Value.Score),
            review.CustomerServiceRating,
            review.UnexcusedAbsences ?? 0);
        review.OverallScore = Scoring.Score(config, input);
        review.State = ReviewState.Submitted;
        review.SubmittedAt = now;
        review.UpdatedAt = now;
        review.ChangeLog.Add(new ChangeLogEntry(now, user.EmployeeId, "submitted"));
        _reviews.Update(review);
        return review;
    }

    public void VoidSurvey(User user, int surveyId)
    {
        var survey = _surveys.Get(surveyId) ?? throw new NotFoundException("survey not found");
        var review = RequireWritable(user, survey.EmployeeId, survey.Period);

        _surveys.Void(surveyId);
        var now = _clock.GetUtcNow();
        review.ChangeLog.Add(new ChangeLogEntry(now, user.EmployeeId, "survey voided", "surveyId", null, surveyId.ToString()));
        Touch(review);
        _reviews.Update(review);
    }

    public Review Annotate(User user, int employeeId, int period, string? annotation)
    {
        var review = RequireWritable(user, employeeId, period);
        review.CustomerServiceAnnotation = annotation;
        Touch(review);
        _reviews.Update(review);
        return review;
    }

    public Review RePullSnapshot(User user, int employeeId, int period)
    {
        var review = RequireWritable(user, employeeId, period);
        var before = review.CustomerServiceRating;
        Snapshot(review);
        var now = _clock.GetUtcNow();
        review.ChangeLog.Add(new ChangeLogEntry(now, user.EmployeeId, "snapshot re-pulled",
            "customerServiceRating", before?.ToString(), review.CustomerServiceRating?.ToString()));
        Touch(review);
        _reviews.Update(review);
        return review;
    }

    private Review RequireWritable(User user, int employeeId, int period)
    {
        if (!_permissions.CanWriteReview(user, employeeId))
            throw new ForbiddenException("not allowed to write this review");
        var review = _reviews.Get(employeeId, period) ?? throw new NotFoundException("review not found");
        if (!Deadline.IsEditable(Period.Of(period).End, Today(), review.State))
            throw new ForbiddenException("review is locked");
        return review;
    }

    private void Snapshot(Review review)
    {
        review.CustomerServiceRating = CustomerAggregate(review.EmployeeId, review.Period);
        review.UnexcusedAbsences = _attendance.UnexcusedAbsences(review.EmployeeId, review.Period);
    }

    private void Touch(Review review) => review.UpdatedAt = _clock.GetUtcNow();

    private DateOnly Today() => DateOnly.FromDateTime(_clock.GetUtcNow().UtcDateTime);

    private static void ValidateRating(string key, CriterionRating rating, Dictionary<string, string> errors)
    {
        if (rating.Score is < 1 or > 5) errors[key] = "score must be 1-5";
        else if (string.IsNullOrWhiteSpace(rating.Justification)) errors[key] = "justification required";
    }
}
