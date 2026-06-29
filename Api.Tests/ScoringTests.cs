using Domain;

namespace Api.Tests;

public class ScoringTests
{
    private static readonly ScoringConfig Config = new(
        Criteria: new[]
        {
            new Criterion("teamwork", "Team player", 0.2),
            new Criterion("punctuality", "Punctuality", 0.2),
            new Criterion("competence", "Competence", 0.2),
            new Criterion("communication", "Communication", 0.2),
        },
        CustomerSatisfactionWeight: 0.2,
        AbsenceWeight: 0.1);

    private static ScoreInput Input(int criterionScore, double? customer, int absences) => new(
        CriterionScores: new Dictionary<string, int>
        {
            ["teamwork"] = criterionScore,
            ["punctuality"] = criterionScore,
            ["competence"] = criterionScore,
            ["communication"] = criterionScore,
        },
        CustomerServiceRating: customer,
        UnexcusedAbsences: absences);

    [Fact]
    public void All_ones_floors_at_one()
    {
        var score = Scoring.Score(Config, Input(1, customer: 1, absences: 0));

        Assert.Equal(1.0, score!.Value, 2);
    }

    [Fact]
    public void All_fives_tops_at_five()
    {
        var score = Scoring.Score(Config, Input(5, customer: 5, absences: 0));

        Assert.Equal(5.0, score!.Value, 2);
    }

    [Fact]
    public void Absences_pull_the_score_down()
    {
        var score = Scoring.Score(Config, Input(5, customer: 5, absences: 10));

        Assert.Equal(4.0, score!.Value, 2);
    }

    [Fact]
    public void Missing_customer_rating_renormalizes_criteria()
    {
        var score = Scoring.Score(Config, Input(3, customer: null, absences: 0));

        Assert.Equal(3.0, score!.Value, 2);
    }

    [Fact]
    public void Mixed_mid_range_case()
    {
        var input = new ScoreInput(
            CriterionScores: new Dictionary<string, int>
            {
                ["teamwork"] = 2,
                ["punctuality"] = 3,
                ["competence"] = 4,
                ["communication"] = 5,
            },
            CustomerServiceRating: 4,
            UnexcusedAbsences: 2);

        var score = Scoring.Score(Config, input);

        Assert.Equal(3.4, score!.Value, 2);
    }

    [Fact]
    public void Incomplete_review_scores_null()
    {
        var input = new ScoreInput(
            CriterionScores: new Dictionary<string, int>
            {
                ["teamwork"] = 4,
                ["punctuality"] = 4,
            },
            CustomerServiceRating: 4,
            UnexcusedAbsences: 0);

        Assert.Null(Scoring.Score(Config, input));
    }
}
