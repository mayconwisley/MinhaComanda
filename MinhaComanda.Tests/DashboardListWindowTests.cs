using MinhaComanda.Modules.Tab.Application;
using Xunit;

namespace MinhaComanda.Tests;

public sealed class DashboardListWindowTests
{
    [Theory]
    [InlineData(0, 0, false)]
    [InlineData(1, 1, false)]
    [InlineData(5, 5, false)]
    [InlineData(6, 5, true)]
    [InlineData(100, 5, true)]
    public void ForCount_LimitsVisibleCardsWithoutDiscardingTheRest(int count, int visible, bool canScroll)
    {
        var window = DashboardListWindow.ForCount(count);
        Assert.Equal(visible, window.VisibleCount);
        Assert.Equal(canScroll, window.CanScroll);
    }

    [Fact]
    public void ForCount_RejectsNegativeCount() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => DashboardListWindow.ForCount(-1));
}
