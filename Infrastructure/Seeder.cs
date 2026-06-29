using Bogus;

namespace Infrastructure;

public record SeedOptions(int EmployeeCount = 50, int Seed = 12345);

public static class Seeder
{
    private static readonly string[] Departments =
        { "Engineering", "Sales", "Support", "Marketing", "Operations" };

    public static InMemoryDatabase Build(TimeProvider clock, SeedOptions? options = null)
    {
        options ??= new SeedOptions();
        Randomizer.Seed = new Random(options.Seed);
        var faker = new Faker();
        var db = new InMemoryDatabase();

        var today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var periods = BuildPeriods(today);
        var earliest = periods[0];

        Employee Make(int id, int? managerId, string dept, int joinYearsAgo)
        {
            var joinDate = today.AddDays(-(joinYearsAgo * 365 + faker.Random.Int(0, 200)));
            return new Employee
            {
                Id = id,
                FirstName = faker.Name.FirstName(),
                MiddleName = faker.Random.Bool(0.3f) ? faker.Name.FirstName() : null,
                LastName = faker.Name.LastName(),
                JoinDate = joinDate,
                ManagerId = managerId,
                Department = dept,
            };
        }

        db.Employees.Add(Make(1, null, "Executive", 8));
        db.Employees.Add(Make(2, 1, "Operations", 6));
        db.Employees.Add(Make(3, 2, "Engineering", 5));
        db.Employees.Add(Make(4, 2, "Sales", 5));

        var managers = new[] { 3, 4 };
        for (var id = 5; id <= options.EmployeeCount; id++)
        {
            var managerId = managers[id % managers.Length];
            var dept = faker.PickRandom(Departments);
            db.Employees.Add(Make(id, managerId, dept, faker.Random.Int(0, 4)));
        }

        db.Employees.First(e => e.Id == 7).JoinDate = earliest.End.AddMonths(4);
        db.Employees.First(e => e.Id == 8).SeparationDate = periods[^1].End.AddMonths(-2);

        string Email(int employeeId)
        {
            var e = db.Employees.First(x => x.Id == employeeId);
            return $"{e.FirstName}.{e.LastName}@example.com".ToLowerInvariant();
        }

        db.Users.Add(new User { Username = Email(1), Password = "admin", Role = UserRole.Admin, EmployeeId = 1 });
        db.Users.Add(new User { Username = Email(2), Password = "pw", Role = UserRole.Manager, EmployeeId = 2 });
        db.Users.Add(new User { Username = Email(3), Password = "pw", Role = UserRole.Manager, EmployeeId = 3 });
        db.Users.Add(new User { Username = Email(4), Password = "pw", Role = UserRole.Manager, EmployeeId = 4 });

        var delegated = db.Employees.First(e => e.ManagerId == 4);
        db.Delegations.Add(new Delegation { ManagerId = 3, EmployeeId = delegated.Id });

        var surveyId = 1;
        var reviewId = 1;
        foreach (var period in periods)
        {
            var isCurrent = period.Code == periods[^1].Code;
            foreach (var employee in db.Employees)
            {
                if (employee.ManagerId is null || !ActiveIn(employee, period)) continue;

                var absences = faker.Random.WeightedRandom(new[] { 0, 1, 2, 4, 8 }, new[] { 0.5f, 0.25f, 0.15f, 0.07f, 0.03f });
                db.Attendance.Add(new AttendanceRecord
                {
                    EmployeeId = employee.Id,
                    Period = period.Code,
                    UnexcusedAbsences = absences,
                });

                var surveys = new List<SurveyRecord>();
                var count = faker.Random.Int(3, 8);
                for (var i = 0; i < count; i++)
                {
                    var survey = new SurveyRecord
                    {
                        Id = surveyId++,
                        EmployeeId = employee.Id,
                        Period = period.Code,
                        Rating = faker.Random.Int(1, 5),
                    };
                    surveys.Add(survey);
                    db.Surveys.Add(survey);
                }

                db.Reviews.Add(BuildReview(ref reviewId, employee, period, isCurrent, absences, surveys, db.ScoringConfig, faker));
            }
        }

        return db;
    }

    private static Period[] BuildPeriods(DateOnly today)
    {
        var current = Period.Current(today);
        return new[] { current.Previous().Previous(), current.Previous(), current };
    }

    private static bool ActiveIn(Employee employee, Period period)
        => employee.JoinDate <= period.End
        && (employee.SeparationDate is null || employee.SeparationDate > period.End);

    private static Review BuildReview(ref int reviewId, Employee employee, Period period, bool isCurrent,
        int absences, List<SurveyRecord> surveys, ScoringConfig config, Faker faker)
    {
        var owner = employee.ManagerId ?? 0;
        var completion = period.End.AddDays(1);
        var created = ToOffset(completion);

        var review = new Review
        {
            Id = reviewId++,
            EmployeeId = employee.Id,
            Period = period.Code,
            ManagerId = owner,
            CreatedAt = created,
            UpdatedAt = created,
        };
        review.ChangeLog.Add(new ChangeLogEntry(created, owner, "created"));

        var mode = isCurrent ? employee.Id % 4 : 3;
        if (mode == 0) return review;

        var skip = mode == 1 ? config.Criteria[^1].Key : null;
        foreach (var criterion in config.Criteria)
        {
            if (criterion.Key == skip) continue;
            review.CriterionRatings[criterion.Key] = new CriterionRating(faker.Random.Int(2, 5), faker.Lorem.Sentence());
        }
        review.OverallNote = faker.Lorem.Sentence();
        review.State = ReviewState.Draft;
        review.ChangeLog.Add(new ChangeLogEntry(created, owner, "started"));

        if (mode != 3) return review;

        var submitted = ToOffset(completion.AddDays(9));
        review.CustomerServiceRating = SurveyAggregate.Average(surveys);
        review.UnexcusedAbsences = absences;
        var input = new ScoreInput(
            review.CriterionRatings.ToDictionary(kv => kv.Key, kv => kv.Value.Score),
            review.CustomerServiceRating,
            absences);
        review.OverallScore = Scoring.Score(config, input);
        review.State = ReviewState.Submitted;
        review.SubmittedAt = submitted;
        review.UpdatedAt = submitted;
        review.ChangeLog.Add(new ChangeLogEntry(submitted, owner, "submitted"));
        return review;
    }

    private static DateTimeOffset ToOffset(DateOnly date)
        => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
