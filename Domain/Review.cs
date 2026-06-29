namespace Domain;

public enum ReviewState { NotStarted, Draft, Submitted }

public record CriterionRating(int Score, string Justification);

public record ChangeLogEntry(
    DateTimeOffset Timestamp,
    int ActorId,
    string Event,
    string? Field = null,
    string? Before = null,
    string? After = null);

public class Review
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public int Period { get; set; }
    public int ManagerId { get; set; }
    public ReviewState State { get; set; } = ReviewState.NotStarted;
    public Dictionary<string, CriterionRating> CriterionRatings { get; set; } = new();
    public string? OverallNote { get; set; }
    public double? CustomerServiceRating { get; set; }
    public string? CustomerServiceAnnotation { get; set; }
    public int? UnexcusedAbsences { get; set; }
    public double? OverallScore { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public DateTimeOffset? SubmittedAt { get; set; }
    public List<ChangeLogEntry> ChangeLog { get; set; } = new();
}
