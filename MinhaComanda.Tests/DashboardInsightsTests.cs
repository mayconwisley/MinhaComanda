using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;
using Xunit;

namespace MinhaComanda.Tests;

public sealed class DashboardInsightsTests
{
    [Fact]
    public void Previous_RollingWindowMatchingMonthKeepsEqualDuration()
    {
        var rolling = new DashboardPeriod(new(2026, 4, 1), new(2026, 4, 30));
        var calendar = DashboardPeriod.CurrentMonth(new(2026, 4, 15));

        Assert.Equal(new DateOnly(2026, 3, 2), rolling.Previous()!.Start);
        Assert.Equal(new DateOnly(2026, 3, 1), calendar.Previous()!.Start);
        Assert.Equal(new DateOnly(2026, 3, 31), calendar.Previous()!.End);
    }

    [Fact]
    public async Task Report_ComparesCalendarMonthsAndGroupsPeopleAndItems()
    {
        var ana = Guid.NewGuid();
        var bia = Guid.NewGuid();
        var anotherAna = Guid.NewGuid();
        var tabs = new[]
        {
            Tab(12, 10, [new(ana, "Ana"), new(bia, "Bia")],
                [new(Guid.NewGuid(), "Suco", 9m, 1, [ana]), new(Guid.NewGuid(), "Porção", 12m, 1, [ana, bia])]),
            Tab(12, 11, [new(anotherAna, "ana")], [new(Guid.NewGuid(), "suco", 3m, 2, [anotherAna])]),
            Tab(11, 30, [], [new(Guid.NewGuid(), "Outro", 10m, 1, [])])
        };
        var query = new GetDashboardReport(new Repository(tabs));

        var report = await query.ExecuteAsync(DashboardPeriod.CurrentMonth(new DateOnly(2026, 12, 15)), TimeZoneInfo.Utc);

        Assert.Equal(27m, report.TotalSpent);
        var comparison = Assert.IsType<PeriodComparison>(report.Comparison);
        Assert.Equal(10m, comparison.PreviousTotal);
        Assert.Equal(17m, comparison.Difference);
        Assert.Equal(170m, comparison.Percentage);
        Assert.Equal(new DateOnly(2026, 11, 1), comparison.Period.Start);
        Assert.Equal(21m, report.People.Single(person => person.Name.Equals("Ana", StringComparison.OrdinalIgnoreCase)).Total);
        Assert.Equal(6m, report.People.Single(person => person.Name == "Bia").Total);
        var juice = report.Items.Single(item => item.Description.Equals("Suco", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(15m, juice.Total);
        Assert.Equal(3, juice.Quantity);
        Assert.Equal(2, juice.TabCount);
    }

    [Fact]
    public async Task Report_HandlesZeroBaselineAndUnboundedPeriod()
    {
        var query = new GetDashboardReport(new Repository([]));
        var bounded = await query.ExecuteAsync(new(new(2026, 12, 2), new(2026, 12, 4)), TimeZoneInfo.Utc);
        var all = await query.ExecuteAsync(new(null, null), TimeZoneInfo.Utc);

        Assert.Equal(new DateOnly(2026, 11, 29), bounded.Comparison!.Period.Start);
        Assert.Null(bounded.Comparison.Percentage);
        Assert.Null(all.Comparison);
        Assert.Empty(all.People);
        Assert.Empty(all.Items);
    }

    [Fact]
    public async Task Report_LimitsItemsByTotal()
    {
        var person = Guid.NewGuid();
        var items = Enumerable.Range(1, 12)
            .Select(number => new OrderItemSnapshot(Guid.NewGuid(), $"Item {number}", number, 1, [person]))
            .ToArray();
        var query = new GetDashboardReport(new Repository([Tab(12, 1, [new(person, "Ana")], items)]));

        var report = await query.ExecuteAsync(new(null, null), TimeZoneInfo.Utc);

        Assert.Equal(10, report.Items.Count);
        Assert.Equal(12m, report.Items[0].Total);
        Assert.Equal(3m, report.Items[^1].Total);
    }

    private static TabSnapshot Tab(int month, int day, ParticipantSnapshot[] people, OrderItemSnapshot[] items) =>
        new(Guid.NewGuid(), "Bar", new DateTimeOffset(2026, month, day, 10, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, month, day, 12, 0, 0, TimeSpan.Zero), people, items);

    private sealed class Repository(TabSnapshot[] tabs) : ITabRepository
    {
        public Task<IReadOnlyCollection<TabSnapshot>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<TabSnapshot>>(tabs);
        public Task<TabSnapshot?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(tabs.FirstOrDefault(tab => tab.Id == id));
        public Task SaveAsync(TabSnapshot tab, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
