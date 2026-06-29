namespace Application;

public static class SurveyAggregate
{
    public static double? Average(IEnumerable<SurveyRecord> records)
    {
        var ratings = records.Where(r => !r.Voided).Select(r => r.Rating).ToList();
        return ratings.Count == 0 ? null : ratings.Average();
    }
}
