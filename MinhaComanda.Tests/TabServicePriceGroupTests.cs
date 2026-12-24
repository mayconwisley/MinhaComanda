using MinhaComanda.Modules.Tab.Application;
using Xunit;

namespace MinhaComanda.Tests;

public sealed partial class TabServiceTests
{
    [Fact]
    public async Task UpdatePrices_ChangesEverySelectedBatchAndPreservesParticipants()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Bar", ["Ana", "Bia"], Arrival);
        var people = tab.Participants.Select(person => person.Id).ToArray();
        await service.AddItemAsync(tab.Id, "Cerveja", 12.67m, 1, [people[0]]);
        await service.AddItemAsync(tab.Id, "Cerveja", 12.67m, 2, people);
        var before = (await service.GetByIdAsync(tab.Id))!.Items.ToArray();

        await service.UpdateItemPricesAsync(tab.Id, before.Select(item => item.Id).ToArray(), 12.66m);

        var after = (await service.GetByIdAsync(tab.Id))!.Items.ToArray();
        Assert.All(after, item => Assert.Equal(12.66m, item.UnitPrice));
        Assert.Equal(37.98m, after.Sum(item => item.UnitPrice * item.Quantity));
        Assert.Equal(before.Select(item => item.Quantity), after.Select(item => item.Quantity));
        Assert.Equal(before[0].ParticipantIds, after[0].ParticipantIds);
        Assert.Equal(before[1].ParticipantIds, after[1].ParticipantIds);
    }

    [Fact]
    public async Task UpdatePrices_RejectsMissingOrSettledBatchesWithoutPartialChanges()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Bar", ["Ana", "Bia"], Arrival);
        var people = tab.Participants.Select(person => person.Id).ToArray();
        await service.AddItemAsync(tab.Id, "Cerveja", 10m, 1, [people[0]]);
        await service.AddItemAsync(tab.Id, "Cerveja", 10m, 1, [people[1]]);
        var items = (await service.GetByIdAsync(tab.Id))!.Items.ToArray();
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateItemPricesAsync(tab.Id, [items[0].Id, Guid.NewGuid()], 9m));
        await service.SettleAndRemoveParticipantAsync(tab.Id, people[0], Arrival);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateItemPricesAsync(tab.Id, items.Select(item => item.Id).ToArray(), 9m));
        Assert.All((await service.GetByIdAsync(tab.Id))!.Items, item => Assert.Equal(10m, item.UnitPrice));
    }
}
