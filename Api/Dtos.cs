namespace Api;

public record LoginRequest(string Username, string Password);

public record CurrentUserDto(string Username, string Role, int EmployeeId, string Name);

public record EmployeeSummary(
    int Id, string FirstName, string? MiddleName, string LastName,
    string Department, DateOnly JoinDate, DateOnly? SeparationDate);

public record ReviewSummary(int Period, string PeriodLabel, string State, string Status, double? OverallScore);

public record EmployeeDetail(EmployeeSummary Employee, int CurrentPeriod, IReadOnlyList<ReviewSummary> Reviews);

public record CriterionRatingDto(string Key, string Label, double Weight, int? Score, string? Justification);

public record ChangeLogDto(DateTimeOffset Timestamp, int ActorId, string Event, string? Field, string? Before, string? After);

public record ReviewDto(
    int EmployeeId, int Period, string PeriodLabel, int ManagerId, string State, string Status, bool Editable,
    IReadOnlyList<CriterionRatingDto> Criteria, string? OverallNote,
    double? CustomerServiceRating, string? CustomerServiceAnnotation, int UnexcusedAbsences,
    double? ScorePreview, double? OverallScore,
    DateTimeOffset? CreatedAt, DateTimeOffset? UpdatedAt, DateTimeOffset? SubmittedAt,
    IReadOnlyList<ChangeLogDto> ChangeLog);

public record CriterionRatingInput(int Score, string Justification);

public record SaveDraftRequest(Dictionary<string, CriterionRatingInput> Ratings, string? OverallNote);

public record AnnotateRequest(string? Annotation);

public record SurveyDto(int Id, int Rating, bool Voided);

public record PerformerRow(int EmployeeId, string Name, string Department, double? Score);

public record LowestPerformersDto(int Period, string PeriodLabel, IReadOnlyList<PerformerRow> Rows);

public record CriterionDto(string Key, string Label, double Weight);

public record ScoringConfigDto(IReadOnlyList<CriterionDto> Criteria, double CustomerSatisfactionWeight, double AbsenceWeight);

public static class Present
{
    public static EmployeeSummary Summary(Employee e)
        => new(e.Id, e.FirstName, e.MiddleName, e.LastName, e.Department, e.JoinDate, e.SeparationDate);

    public static string FullName(Employee e)
        => string.Join(' ', new[] { e.FirstName, e.MiddleName, e.LastName }.Where(s => !string.IsNullOrWhiteSpace(s)));

    public static CurrentUserDto CurrentUser(User user, Employee? employee)
        => new(user.Username, user.Role.ToString(), user.EmployeeId, employee is null ? user.Username : FullName(employee));

    public static ScoringConfigDto Config(ScoringConfig config)
        => new(
            config.Criteria.Select(c => new CriterionDto(c.Key, c.Label, c.Weight)).ToList(),
            config.CustomerSatisfactionWeight,
            config.AbsenceWeight);
}
