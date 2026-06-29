namespace Application;

public interface IEmployeeSource
{
    IReadOnlyList<Employee> All();
    Employee? Get(int id);
    IReadOnlyList<Delegation> Delegations();
}

public interface ICustomerSatisfactionSource
{
    IReadOnlyList<SurveyRecord> ForPeriod(int employeeId, int period);
    SurveyRecord? Get(int surveyId);
    void Void(int surveyId);
}

public interface IAttendanceSource
{
    int UnexcusedAbsences(int employeeId, int period);
}

public interface IReviewStore
{
    Review? Get(int employeeId, int period);
    Review? GetById(int id);
    IReadOnlyList<Review> ForEmployee(int employeeId);
    IReadOnlyList<Review> ForPeriod(int period);
    Review Add(Review review);
    void Update(Review review);
}

public interface IUserStore
{
    User? FindByUsername(string username);
    User? GetByEmployeeId(int employeeId);
}

public interface IScoringConfigStore
{
    ScoringConfig Get();
    void Save(ScoringConfig config);
}
