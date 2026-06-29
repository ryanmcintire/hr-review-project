namespace Domain;

public readonly record struct Period(int Code)
{
    public int Year => Code / 10;
    public int Half => Code % 10;

    public DateOnly End => Half == 1
        ? new DateOnly(Year, 6, 30)
        : new DateOnly(Year, 12, 31);

    public static Period Of(int code) => new(code);

    public static Period FromYearHalf(int year, int half) => new(year * 10 + half);

    public static Period Current(DateOnly today)
    {
        if (today >= new DateOnly(today.Year, 12, 31)) return FromYearHalf(today.Year, 2);
        if (today >= new DateOnly(today.Year, 6, 30)) return FromYearHalf(today.Year, 1);
        return FromYearHalf(today.Year - 1, 2);
    }

    public Period Previous() => Half == 2
        ? FromYearHalf(Year, 1)
        : FromYearHalf(Year - 1, 2);

    public override string ToString() => $"H{Half} {Year}";
}
