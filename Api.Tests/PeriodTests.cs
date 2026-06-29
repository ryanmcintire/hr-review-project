using Domain;

namespace Api.Tests;

public class PeriodTests
{
    [Fact]
    public void Code_decodes_to_year_half_and_end()
    {
        var p = Period.Of(20262);

        Assert.Equal(2026, p.Year);
        Assert.Equal(2, p.Half);
        Assert.Equal(new DateOnly(2026, 12, 31), p.End);
    }

    [Fact]
    public void First_half_ends_in_june()
    {
        Assert.Equal(new DateOnly(2026, 6, 30), Period.Of(20261).End);
    }

    [Theory]
    [InlineData(2026, 1, 10, 20252)]
    [InlineData(2026, 6, 29, 20252)]
    [InlineData(2026, 6, 30, 20261)]
    [InlineData(2026, 8, 1, 20261)]
    [InlineData(2026, 12, 31, 20262)]
    public void Current_is_the_latest_ended_period(int y, int m, int d, int expected)
    {
        Assert.Equal(expected, Period.Current(new DateOnly(y, m, d)).Code);
    }

    [Fact]
    public void Previous_steps_back_one_half()
    {
        Assert.Equal(20261, Period.Of(20262).Previous().Code);
        Assert.Equal(20252, Period.Of(20261).Previous().Code);
    }
}
