using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;
using Xunit;

namespace MinhaComanda.Tests;

public sealed class ItemParticipationGroupsTests
{
    [Fact]
    public void Create_CombinesOnlyMatchingParticipantSets()
    {
        var ana = Guid.NewGuid();
        var bia = Guid.NewGuid();
        var items = new[]
        {
            new OrderItemSnapshot(Guid.NewGuid(), "Cerveja", 12m, 2, [ana, bia]),
            new OrderItemSnapshot(Guid.NewGuid(), "Cerveja", 12m, 3, [bia, ana]),
            new OrderItemSnapshot(Guid.NewGuid(), "Cerveja", 12m, 1, [ana])
        };

        var groups = ItemParticipationGroups.Create(items);

        Assert.Equal(2, groups.Count);
        Assert.Equal(5, groups.Single(group => group.ParticipantIds.Count == 2).Quantity);
        Assert.Equal(1, groups.Single(group => group.ParticipantIds.Count == 1).Quantity);
        Assert.Equal(6, groups.Sum(group => group.Quantity));
    }

    [Fact]
    public void Create_EmptyItems_ReturnsNoGroups()
    {
        Assert.Empty(ItemParticipationGroups.Create([]));
    }
}
