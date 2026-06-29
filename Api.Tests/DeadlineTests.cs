using Domain;

namespace Api.Tests;

public class DeadlineTests
{
    private static readonly DateOnly PeriodEnd = new(2026, 6, 30);

    [Fact]
    public void Before_due_is_open()
    {
        var status = Deadline.Status(PeriodEnd, new DateOnly(2026, 7, 10), ReviewState.Draft);

        Assert.Equal(ReviewStatus.Open, status);
    }

    [Fact]
    public void In_grace_window_is_overdue_but_editable()
    {
        var status = Deadline.Status(PeriodEnd, new DateOnly(2026, 7, 20), ReviewState.Draft);

        Assert.Equal(ReviewStatus.Overdue, status);
        Assert.True(Deadline.IsEditable(PeriodEnd, new DateOnly(2026, 7, 20), ReviewState.Draft));
    }

    [Fact]
    public void Due_day_and_cutoff_day_are_still_in_grace()
    {
        Assert.Equal(ReviewStatus.Overdue, Deadline.Status(PeriodEnd, new DateOnly(2026, 7, 15), ReviewState.Draft));
        Assert.Equal(ReviewStatus.Overdue, Deadline.Status(PeriodEnd, new DateOnly(2026, 7, 30), ReviewState.Draft));
    }

    [Fact]
    public void After_cutoff_locks()
    {
        var status = Deadline.Status(PeriodEnd, new DateOnly(2026, 7, 31), ReviewState.Draft);

        Assert.Equal(ReviewStatus.Locked, status);
        Assert.False(Deadline.IsEditable(PeriodEnd, new DateOnly(2026, 7, 31), ReviewState.Draft));
    }

    [Fact]
    public void Submitted_stays_submitted_past_cutoff()
    {
        var status = Deadline.Status(PeriodEnd, new DateOnly(2026, 8, 15), ReviewState.Submitted);

        Assert.Equal(ReviewStatus.Submitted, status);
    }

    [Fact]
    public void Year_end_period_completes_in_january()
    {
        var decEnd = new DateOnly(2025, 12, 31);

        Assert.Equal(ReviewStatus.Open, Deadline.Status(decEnd, new DateOnly(2026, 1, 10), ReviewState.NotStarted));
        Assert.Equal(ReviewStatus.Overdue, Deadline.Status(decEnd, new DateOnly(2026, 1, 20), ReviewState.NotStarted));
        Assert.Equal(ReviewStatus.Locked, Deadline.Status(decEnd, new DateOnly(2026, 2, 1), ReviewState.NotStarted));
    }
}
