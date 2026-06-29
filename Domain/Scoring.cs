namespace Domain;

public record Criterion(string Key, string Label, double Weight);

public record ScoringConfig(
    IReadOnlyList<Criterion> Criteria,
    double CustomerSatisfactionWeight,
    double AbsenceWeight);

public record ScoreInput(
    IReadOnlyDictionary<string, int> CriterionScores,
    double? CustomerServiceRating,
    int UnexcusedAbsences);

public static class Scoring
{
    public static int AbsencePenalty(int unexcusedAbsences) => unexcusedAbsences;

    public static double? Score(ScoringConfig config, ScoreInput input)
    {
        double criteriaTotal = 0;
        foreach (var criterion in config.Criteria)
        {
            if (!input.CriterionScores.TryGetValue(criterion.Key, out var score))
                return null;
            criteriaTotal += criterion.Weight * score;
        }

        double positive;
        if (input.CustomerServiceRating is double rating)
        {
            positive = config.CustomerSatisfactionWeight * rating + criteriaTotal;
        }
        else
        {
            positive = criteriaTotal / (1.0 - config.CustomerSatisfactionWeight);
        }

        var penalty = config.AbsenceWeight * AbsencePenalty(input.UnexcusedAbsences);
        return Math.Round(positive - penalty, 2);
    }
}
