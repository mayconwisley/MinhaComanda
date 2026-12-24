using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;
using Xunit;

namespace MinhaComanda.Tests;

public sealed class DashboardReportTests
{
    private static readonly TimeZoneInfo Zone = TimeZoneInfo.CreateCustomTimeZone("Teste", TimeSpan.FromHours(-3), "Teste", "Teste");

    [Fact]
    public async Task Report_UsesLocalClosingDateAndExcludesOpenTabs()
    {
        var repository = new ReportRepository(
            Tab("Café", "2026-12-01T01:00:00Z", 10m),
            Tab("café", "2026-12-01T04:00:00Z", 20m),
            Tab("Bar", null, 100m));
        var query = new GetDashboardReport(repository);

        var report = await query.ExecuteAsync(new DashboardPeriod(new(2026, 12, 1), new(2026, 12, 31)), Zone);

        Assert.Equal(1, report.TabCount);
        Assert.Equal(20m, report.TotalSpent);
        Assert.Equal(20m, report.AveragePerTab);
        Assert.Equal(new DateOnly(2026, 12, 1), Assert.Single(report.Trend).Date);
        Assert.Equal(20m, Assert.Single(report.Establishments).Total);
        Assert.Equal(20m, Assert.Single(report.Recent).Total);
    }

    [Fact]
    public async Task Report_GroupsEstablishmentsAndLimitsRecentToFive()
    {
        var tabs = Enumerable.Range(1, 7)
            .Select(day => Tab(day % 2 == 0 ? "CAFÉ" : "Café", $"2026-12-{day:00}T12:00:00Z", day))
            .ToArray();
        var report = await new GetDashboardReport(new ReportRepository(tabs))
            .ExecuteAsync(new DashboardPeriod(null, null), Zone);

        Assert.Equal(7, report.TabCount);
        Assert.Equal(28m, report.TotalSpent);
        Assert.Equal(4m, report.AveragePerTab);
        Assert.Equal(7, Assert.Single(report.Establishments).Visits);
        Assert.Equal(5, report.Recent.Count);
        Assert.Equal(7m, report.Recent[0].Total);
        Assert.False(report.MonthlyTrend);
    }

    [Fact]
    public async Task Report_GroupsLongHistoryByMonthAndHandlesEmptyPeriod()
    {
        var query = new GetDashboardReport(new ReportRepository(
            Tab("Bar", "2026-01-10T12:00:00Z", 10m),
            Tab("Bar", "2026-03-10T12:00:00Z", 20m)));

        var report = await query.ExecuteAsync(new DashboardPeriod(null, null), Zone);
        var empty = await query.ExecuteAsync(new DashboardPeriod(new(2026, 2, 1), new(2026, 2, 28)), Zone);

        Assert.True(report.MonthlyTrend);
        Assert.Equal(2, report.Trend.Count);
        Assert.Equal(0m, empty.AveragePerTab);
        Assert.Empty(empty.Recent);
    }

    [Fact]
    public async Task Report_RejectsInvertedPeriod()
    {
        var query = new GetDashboardReport(new ReportRepository());
        await Assert.ThrowsAsync<ArgumentException>(() =>
            query.ExecuteAsync(new DashboardPeriod(new(2026, 2, 1), new(2026, 1, 1)), Zone));
    }

    [Fact]
    public void PreviousMonth_HandlesYearBoundary()
    {
        var period = DashboardPeriod.PreviousMonth(new DateOnly(2026, 1, 15));
        Assert.Equal(new DateOnly(2025, 12, 1), period.Start);
        Assert.Equal(new DateOnly(2025, 12, 31), period.End);
    }

    private static TabSnapshot Tab(string name, string? closedAt, decimal total) =>
        new(Guid.NewGuid(), name, DateTimeOffset.Parse("2025-01-01T00:00:00Z"),
            closedAt is null ? null : DateTimeOffset.Parse(closedAt), [],
            [new OrderItemSnapshot(Guid.NewGuid(), "Item", total, 1, [])]);

    private sealed class ReportRepository(params TabSnapshot[] tabs) : ITabRepository
    {
        public Task<IReadOnlyCollection<TabSnapshot>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<TabSnapshot>>(tabs);

        public Task<TabSnapshot?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(tabs.FirstOrDefault(tab => tab.Id == id));

        public Task SaveAsync(TabSnapshot tab, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }
}
