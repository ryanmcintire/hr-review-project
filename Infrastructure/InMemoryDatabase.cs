namespace Infrastructure;

public class InMemoryDatabase
{
    public List<Employee> Employees { get; } = new();
    public List<User> Users { get; } = new();
    public List<Review> Reviews { get; } = new();
    public List<SurveyRecord> Surveys { get; } = new();
    public List<AttendanceRecord> Attendance { get; } = new();
    public List<Delegation> Delegations { get; } = new();
    public ScoringConfig ScoringConfig { get; set; } = DefaultScoringConfig.Value;

    public int NextReviewId() => Reviews.Count == 0 ? 1 : Reviews.Max(r => r.Id) + 1;
}
