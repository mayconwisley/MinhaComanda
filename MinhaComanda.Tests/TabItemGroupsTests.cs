using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;
using Xunit;

namespace MinhaComanda.Tests;

public sealed class TabItemGroupsTests
{
    [Fact]
    public void Create_GroupsNamesWithoutLosingPricesOrParticipants()
    {
        var first = new OrderItemSnapshot(Guid.NewGuid(), "Cerveja", 12.67m, 1, [Guid.NewGuid()]);
        var second = new OrderItemSnapshot(Guid.NewGuid(), " cerveja ", 12.66m, 2, [Guid.NewGuid()]);
        var other = new OrderItemSnapshot(Guid.NewGuid(), "Água", 3m, 1, [Guid.NewGuid()]);

        var groups = TabItemGroups.Create([first, second, other]);

        Assert.Equal(2, groups.Count);
        Assert.Equal(3, groups[0].Quantity);
        Assert.Equal(37.99m, groups[0].Total);
        Assert.True(groups[0].HasMultiplePrices);
        Assert.Equal(new[] { first, second }, groups[0].Batches);
        Assert.False(groups[1].HasMultiplePrices);
    }
}
