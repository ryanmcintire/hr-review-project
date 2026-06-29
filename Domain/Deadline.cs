namespace Domain;

public enum ReviewStatus { Open, Overdue, Locked, Submitted }

public static class Deadline
{
    public static ReviewStatus Status(DateOnly periodEnd, DateOnly today, ReviewState state)
    {
        if (state == ReviewState.Submitted) return ReviewStatus.Submitted;
        if (today < Due(periodEnd)) return ReviewStatus.Open;
        if (today <= Cutoff(periodEnd)) return ReviewStatus.Overdue;
        return ReviewStatus.Locked;
    }

    public static bool IsEditable(DateOnly periodEnd, DateOnly today, ReviewState state)
        => Status(periodEnd, today, state) is ReviewStatus.Open or ReviewStatus.Overdue;

    public static DateOnly Due(DateOnly periodEnd) => CompletionDay(periodEnd, 15);

    public static DateOnly Cutoff(DateOnly periodEnd) => CompletionDay(periodEnd, 30);

    private static DateOnly CompletionDay(DateOnly periodEnd, int day)
    {
        var month = periodEnd.AddDays(1);
        return new DateOnly(month.Year, month.Month, day);
    }
}
