using MinhaComanda.Modules.Tab.Application;
using Xunit;

namespace MinhaComanda.Tests;

public sealed class DashboardPeriodPresetTests
{
    [Fact]
    public void CurrentMonth_UsesCalendarBoundariesInLeapYear()
    {
        var period = DashboardPeriod.FromPreset(DashboardPeriodPreset.CurrentMonth, new(2024, 2, 15));
        Assert.Equal(new DateOnly(2024, 2, 1), period.Start);
        Assert.Equal(new DateOnly(2024, 2, 29), period.End);
        Assert.True(period.IsCalendarMonth);
    }

    [Fact]
    public void PreviousMonth_CrossesYearBoundary()
    {
        var period = DashboardPeriod.FromPreset(DashboardPeriodPreset.PreviousMonth, new(2027, 1, 3));
        Assert.Equal(new DateOnly(2026, 12, 1), period.Start);
        Assert.Equal(new DateOnly(2026, 12, 31), period.End);
        Assert.True(period.IsCalendarMonth);
    }

    [Fact]
    public void Last30Days_IncludesTodayAndExactlyThirtyDays()
    {
        var period = DashboardPeriod.FromPreset(DashboardPeriodPreset.Last30Days, new(2027, 1, 3));
        Assert.Equal(new DateOnly(2026, 12, 5), period.Start);
        Assert.Equal(new DateOnly(2027, 1, 3), period.End);
        Assert.False(period.IsCalendarMonth);
    }

    [Fact]
    public void AllTime_HasNoBoundsOrPreviousPeriod()
    {
        var period = DashboardPeriod.FromPreset(DashboardPeriodPreset.AllTime, new(2027, 1, 3));
        Assert.Null(period.Start);
        Assert.Null(period.End);
        Assert.Null(period.Previous());
    }
}
