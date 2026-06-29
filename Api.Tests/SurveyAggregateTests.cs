using Application;
using Domain;

namespace Api.Tests;

public class SurveyAggregateTests
{
    private static SurveyRecord Survey(int rating, bool voided = false)
        => new() { Rating = rating, Voided = voided };

    [Fact]
    public void Average_over_non_voided()
    {
        var average = SurveyAggregate.Average(new[] { Survey(3), Survey(5), Survey(4) });

        Assert.Equal(4.0, average!.Value, 2);
    }

    [Fact]
    public void Voided_surveys_drop_out_of_the_average()
    {
        var average = SurveyAggregate.Average(new[] { Survey(3, voided: true), Survey(5), Survey(4) });

        Assert.Equal(4.5, average!.Value, 2);
    }

    [Fact]
    public void All_voided_is_null()
    {
        Assert.Null(SurveyAggregate.Average(new[] { Survey(3, voided: true), Survey(5, voided: true) }));
    }

    [Fact]
    public void No_surveys_is_null()
    {
        Assert.Null(SurveyAggregate.Average(Array.Empty<SurveyRecord>()));
    }
}
