using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda.Modules.Tab.Application;

public enum DashboardPeriodPreset
{
    CurrentMonth,
    PreviousMonth,
    Last30Days,
    AllTime
}

public sealed record DashboardPeriod(DateOnly? Start, DateOnly? End, bool IsCalendarMonth = false)
{
    public static DashboardPeriod FromPreset(DashboardPeriodPreset preset, DateOnly today) => preset switch
    {
        DashboardPeriodPreset.CurrentMonth => CurrentMonth(today),
        DashboardPeriodPreset.PreviousMonth => PreviousMonth(today),
        DashboardPeriodPreset.Last30Days => new(today.AddDays(-29), today),
        DashboardPeriodPreset.AllTime => new(null, null),
        _ => throw new ArgumentOutOfRangeException(nameof(preset))
    };

    public static DashboardPeriod CurrentMonth(DateOnly today) =>
        new(new DateOnly(today.Year, today.Month, 1), new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month)), true);

    public static DashboardPeriod PreviousMonth(DateOnly today)
    {
        var previous = today.AddMonths(-1);
        return CurrentMonth(previous);
    }

    public DashboardPeriod? Previous()
    {
        if (Start is not { } start || End is not { } end || start > end || start == DateOnly.MinValue)
            return null;

        if (IsCalendarMonth && start.Day == 1 && end == new DateOnly(start.Year, start.Month, DateTime.DaysInMonth(start.Year, start.Month)))
            return PreviousMonth(start);

        var days = end.DayNumber - start.DayNumber + 1;
        if (start.DayNumber < days) return null;
        return new DashboardPeriod(start.AddDays(-days), start.AddDays(-1));
    }
}

public sealed record DailySpending(DateOnly Date, decimal Total);
public sealed record RecentTab(Guid Id, string Establishment, DateTimeOffset ClosedAt, decimal Total);
public sealed record PeriodComparison(DashboardPeriod Period, decimal PreviousTotal, decimal CurrentTotal)
{
    public decimal Difference => CurrentTotal - PreviousTotal;
    public decimal? Percentage => PreviousTotal == 0 ? null : Difference / PreviousTotal * 100m;
}
public sealed record DashboardPerson(string Name, int TabCount, decimal Total, TimeSpan? AverageStay = null, int TimedVisits = 0);
public sealed record DashboardItem(string Description, long Quantity, int TabCount, decimal Total);
public sealed record DashboardReport(
    int TabCount,
    decimal TotalSpent,
    decimal AveragePerTab,
    IReadOnlyList<DailySpending> Trend,
    bool MonthlyTrend,
    IReadOnlyList<EstablishmentSpending> Establishments,
    IReadOnlyList<RecentTab> Recent,
    PeriodComparison? Comparison,
    IReadOnlyList<DashboardPerson> People,
    IReadOnlyList<DashboardItem> Items);

public sealed class GetDashboardReport(ITabRepository repository)
{
    public async Task<DashboardReport> ExecuteAsync(DashboardPeriod period, TimeZoneInfo timeZone, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(timeZone);
        if (period.Start > period.End)
            throw new ArgumentException("O início do período deve ser anterior ou igual ao fim.", nameof(period));

        var tabs = await repository.GetAllAsync(cancellationToken);
        var allClosed = tabs
            .Where(tab => tab.ClosedAt.HasValue)
            .Select(tab => new
            {
                Tab = tab,
                Date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(tab.ClosedAt!.Value, timeZone).DateTime)
            })
            .ToArray();
        var closed = allClosed.Where(entry => Contains(period, entry.Date)).ToArray();

        var total = closed.Sum(entry => entry.Tab.Total);
        var monthlyTrend = closed.Length > 0 && closed.Max(entry => entry.Date).DayNumber - closed.Min(entry => entry.Date).DayNumber > 31;
        var daily = closed.GroupBy(entry => monthlyTrend ? new DateOnly(entry.Date.Year, entry.Date.Month, 1) : entry.Date)
            .OrderBy(group => group.Key)
            .Select(group => new DailySpending(group.Key, group.Sum(entry => entry.Tab.Total)))
            .ToArray();
        var establishments = closed.GroupBy(entry => entry.Tab.EstablishmentName.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => new EstablishmentSpending(group.Key, group.Count(), group.Sum(entry => entry.Tab.Total),
                group.Sum(entry => entry.Tab.Total) / group.Count(),
                VisitDurations.Average(group.Select(entry => VisitDurations.ForTab(entry.Tab, entry.Tab.ClosedAt!.Value))),
                group.Count(entry => VisitDurations.ForTab(entry.Tab, entry.Tab.ClosedAt!.Value).HasValue)))
            .OrderByDescending(entry => entry.Total)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var recent = closed.OrderByDescending(entry => entry.Tab.ClosedAt)
            .ThenBy(entry => entry.Tab.Id)
            .Take(5)
            .Select(entry => new RecentTab(entry.Tab.Id, entry.Tab.EstablishmentName, entry.Tab.ClosedAt!.Value, entry.Tab.Total))
            .ToArray();

        var previous = period.Previous();
        var comparison = previous is null ? null : new PeriodComparison(previous,
            allClosed.Where(entry => Contains(previous, entry.Date)).Sum(entry => entry.Tab.Total), total);

        var people = closed
            .SelectMany(entry =>
            {
                var totals = TabCalculations.CalculateParticipantTotals(entry.Tab);
                return entry.Tab.Participants.Select(person => new
                {
                    Name = person.Name.Trim(),
                    TabId = entry.Tab.Id,
                    Total = totals[person.Id],
                    Stay = VisitDurations.ForParticipant(person, entry.Tab.ClosedAt!.Value, entry.Tab.ClosedAt)
                });
            })
            .GroupBy(person => person.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => new DashboardPerson(group.Key, group.Select(person => person.TabId).Distinct().Count(),
                group.Sum(person => person.Total), VisitDurations.Average(group.Select(person => person.Stay)),
                group.Count(person => person.Stay.HasValue)))
            .OrderByDescending(person => person.Total)
            .ThenBy(person => person.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var items = closed.SelectMany(entry => entry.Tab.Items.Select(item => new { TabId = entry.Tab.Id, Item = item }))
            .GroupBy(entry => entry.Item.Description.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => new DashboardItem(group.Key, group.Sum(entry => (long)entry.Item.Quantity),
                group.Select(entry => entry.TabId).Distinct().Count(), group.Sum(entry => entry.Item.UnitPrice * entry.Item.Quantity)))
            .OrderByDescending(item => item.Total)
            .ThenBy(item => item.Description, StringComparer.OrdinalIgnoreCase)
            .Take(10)
            .ToArray();

        return new DashboardReport(closed.Length, total, closed.Length == 0 ? 0 : total / closed.Length,
            daily, monthlyTrend, establishments, recent, comparison, people, items);
    }

    private static bool Contains(DashboardPeriod period, DateOnly date) =>
        (!period.Start.HasValue || date >= period.Start.Value) && (!period.End.HasValue || date <= period.End.Value);
}
