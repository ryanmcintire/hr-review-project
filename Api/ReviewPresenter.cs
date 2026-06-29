namespace Api;

public class ReviewPresenter
{
    private readonly ReviewService _reviews;
    private readonly IScoringConfigStore _config;
    private readonly IAttendanceSource _attendance;
    private readonly PermissionService _permissions;

    public ReviewPresenter(ReviewService reviews, IScoringConfigStore config,
        IAttendanceSource attendance, PermissionService permissions)
    {
        _reviews = reviews;
        _config = config;
        _attendance = attendance;
        _permissions = permissions;
    }

    public ReviewDto Build(Review? review, int employeeId, int period, User user)
    {
        review ??= new Review { EmployeeId = employeeId, Period = period, State = ReviewState.NotStarted };
        var status = _reviews.StatusOf(review);
        var editable = _permissions.CanWriteReview(user, employeeId)
            && status is ReviewStatus.Open or ReviewStatus.Overdue;

        var criteria = _config.Get().Criteria.Select(c =>
        {
            review.CriterionRatings.TryGetValue(c.Key, out var rating);
            return new CriterionRatingDto(c.Key, c.Label, c.Weight, rating?.Score, rating?.Justification);
        }).ToList();

        double? customer;
        int absences;
        double? preview;
        if (review.State == ReviewState.Submitted)
        {
            customer = review.CustomerServiceRating;
            absences = review.UnexcusedAbsences ?? 0;
            preview = review.OverallScore;
        }
        else
        {
            customer = _reviews.CustomerAggregate(employeeId, period);
            absences = _attendance.UnexcusedAbsences(employeeId, period);
            preview = _reviews.ScorePreview(review);
        }

        return new ReviewDto(
            employeeId, period, Period.Of(period).ToString(), review.ManagerId,
            review.State.ToString(), status.ToString(), editable,
            criteria, review.OverallNote, customer, review.CustomerServiceAnnotation, absences,
            preview, review.OverallScore,
            review.CreatedAt == default ? null : review.CreatedAt,
            review.UpdatedAt == default ? null : review.UpdatedAt,
            review.SubmittedAt,
            review.ChangeLog
                .Select(c => new ChangeLogDto(c.Timestamp, c.ActorId, c.Event, c.Field, c.Before, c.After))
                .ToList());
    }
}
