namespace Infrastructure;

public class InMemoryEmployeeSource : IEmployeeSource
{
    private readonly InMemoryDatabase _db;
    public InMemoryEmployeeSource(InMemoryDatabase db) => _db = db;

    public IReadOnlyList<Employee> All() => _db.Employees;
    public Employee? Get(int id) => _db.Employees.FirstOrDefault(e => e.Id == id);
    public IReadOnlyList<Delegation> Delegations() => _db.Delegations;
}

public class InMemoryCustomerSatisfactionSource : ICustomerSatisfactionSource
{
    private readonly InMemoryDatabase _db;
    public InMemoryCustomerSatisfactionSource(InMemoryDatabase db) => _db = db;

    public IReadOnlyList<SurveyRecord> ForPeriod(int employeeId, int period)
        => _db.Surveys.Where(s => s.EmployeeId == employeeId && s.Period == period).ToList();

    public SurveyRecord? Get(int surveyId) => _db.Surveys.FirstOrDefault(s => s.Id == surveyId);

    public void Void(int surveyId)
    {
        var survey = _db.Surveys.FirstOrDefault(s => s.Id == surveyId);
        if (survey is not null) survey.Voided = true;
    }
}

public class InMemoryAttendanceSource : IAttendanceSource
{
    private readonly InMemoryDatabase _db;
    public InMemoryAttendanceSource(InMemoryDatabase db) => _db = db;

    public int UnexcusedAbsences(int employeeId, int period)
        => _db.Attendance.FirstOrDefault(a => a.EmployeeId == employeeId && a.Period == period)?.UnexcusedAbsences ?? 0;
}

public class InMemoryReviewStore : IReviewStore
{
    private readonly InMemoryDatabase _db;
    public InMemoryReviewStore(InMemoryDatabase db) => _db = db;

    public Review? Get(int employeeId, int period)
        => _db.Reviews.FirstOrDefault(r => r.EmployeeId == employeeId && r.Period == period);

    public Review? GetById(int id) => _db.Reviews.FirstOrDefault(r => r.Id == id);

    public IReadOnlyList<Review> ForEmployee(int employeeId)
        => _db.Reviews.Where(r => r.EmployeeId == employeeId).OrderBy(r => r.Period).ToList();

    public IReadOnlyList<Review> ForPeriod(int period)
        => _db.Reviews.Where(r => r.Period == period).ToList();

    public Review Add(Review review)
    {
        if (review.Id == 0) review.Id = _db.NextReviewId();
        _db.Reviews.Add(review);
        return review;
    }

    public void Update(Review review)
    {
        var index = _db.Reviews.FindIndex(r => r.Id == review.Id);
        if (index >= 0) _db.Reviews[index] = review;
        else _db.Reviews.Add(review);
    }
}

public class InMemoryUserStore : IUserStore
{
    private readonly InMemoryDatabase _db;
    public InMemoryUserStore(InMemoryDatabase db) => _db = db;

    public User? FindByUsername(string username)
        => _db.Users.FirstOrDefault(u => u.Username == username);

    public User? GetByEmployeeId(int employeeId)
        => _db.Users.FirstOrDefault(u => u.EmployeeId == employeeId);
}

public class InMemoryScoringConfigStore : IScoringConfigStore
{
    private readonly InMemoryDatabase _db;
    public InMemoryScoringConfigStore(InMemoryDatabase db) => _db = db;

    public ScoringConfig Get() => _db.ScoringConfig;
    public void Save(ScoringConfig config) => _db.ScoringConfig = config;
}
