namespace Infrastructure;

public static class DefaultScoringConfig
{
    public static ScoringConfig Value { get; } = new(
        Criteria: new[]
        {
            new Criterion("teamwork", "Team player", 0.20),
            new Criterion("punctuality", "Punctuality", 0.15),
            new Criterion("competence", "Competence", 0.25),
            new Criterion("communication", "Communication", 0.10),
            new Criterion("initiative", "Initiative", 0.10),
        },
        CustomerSatisfactionWeight: 0.20,
        AbsenceWeight: 0.10);
}
