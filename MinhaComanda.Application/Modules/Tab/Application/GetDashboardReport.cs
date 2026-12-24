using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda.Modules.Tab.Application;

public sealed record DashboardPeriod(DateOnly? Start, DateOnly? End)
{
    public static DashboardPeriod CurrentMonth(DateOnly today) =>
        new(new DateOnly(today.Year, today.Month, 1), new DateOnly(today.Year, today.Month, DateTime.DaysInMonth(today.Year, today.Month)));

    public static DashboardPeriod PreviousMonth(DateOnly today)
    {
        var previous = today.AddMonths(-1);
        return CurrentMonth(previous);
    }
}

public sealed record DailySpending(DateOnly Date, decimal Total);
public sealed record RecentTab(Guid Id, string Establishment, DateTimeOffset ClosedAt, decimal Total);
public sealed record DashboardReport(
    int TabCount,
    decimal TotalSpent,
    decimal AveragePerTab,
    IReadOnlyList<DailySpending> Trend,
    bool MonthlyTrend,
    IReadOnlyList<EstablishmentSpending> Establishments,
    IReadOnlyList<RecentTab> Recent);

public sealed class GetDashboardReport(ITabRepository repository)
{
    public async Task<DashboardReport> ExecuteAsync(DashboardPeriod period, TimeZoneInfo timeZone, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(period);
        ArgumentNullException.ThrowIfNull(timeZone);
        if (period.Start > period.End)
            throw new ArgumentException("O início do período deve ser anterior ou igual ao fim.", nameof(period));

        var tabs = await repository.GetAllAsync(cancellationToken);
        var closed = tabs
            .Where(tab => tab.ClosedAt.HasValue)
            .Select(tab => new
            {
                Tab = tab,
                Date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(tab.ClosedAt!.Value, timeZone).DateTime)
            })
            .Where(entry => (!period.Start.HasValue || entry.Date >= period.Start.Value)
                && (!period.End.HasValue || entry.Date <= period.End.Value))
            .ToArray();

        var total = closed.Sum(entry => entry.Tab.Total);
        var monthlyTrend = closed.Length > 0 && closed.Max(entry => entry.Date).DayNumber - closed.Min(entry => entry.Date).DayNumber > 31;
        var daily = closed.GroupBy(entry => monthlyTrend ? new DateOnly(entry.Date.Year, entry.Date.Month, 1) : entry.Date)
            .OrderBy(group => group.Key)
            .Select(group => new DailySpending(group.Key, group.Sum(entry => entry.Tab.Total)))
            .ToArray();
        var establishments = closed.GroupBy(entry => entry.Tab.EstablishmentName.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => new EstablishmentSpending(group.Key, group.Count(), group.Sum(entry => entry.Tab.Total),
                group.Sum(entry => entry.Tab.Total) / group.Count()))
            .OrderByDescending(entry => entry.Total)
            .ThenBy(entry => entry.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var recent = closed.OrderByDescending(entry => entry.Tab.ClosedAt)
            .ThenBy(entry => entry.Tab.Id)
            .Take(5)
            .Select(entry => new RecentTab(entry.Tab.Id, entry.Tab.EstablishmentName, entry.Tab.ClosedAt!.Value, entry.Tab.Total))
            .ToArray();

        return new DashboardReport(closed.Length, total, closed.Length == 0 ? 0 : total / closed.Length,
            daily, monthlyTrend, establishments, recent);
    }
}
