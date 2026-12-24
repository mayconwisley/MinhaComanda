using MinhaComanda.Modules.Tab.Application;
using Xunit;

namespace MinhaComanda.Tests;

public sealed partial class TabServiceTests
{
    private static readonly DateTimeOffset Arrival = DateTimeOffset.UnixEpoch;

    [Fact]
    public async Task Create_NormalizesNamesAndRejectsEmptyParticipants()
    {
        var service = new TabService(new InMemoryTabRepository());

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateAsync("Bar", [" "], Arrival));
        var tab = await service.CreateAsync("  Bar  ", [" Ana ", "ana", "", "Bia"], Arrival);

        Assert.Equal("Bar", tab.EstablishmentName);
        Assert.Equal(new[] { "Ana", "Bia" }, tab.Participants.Select(person => person.Name));
        Assert.NotNull(await service.GetByIdAsync(tab.Id));
    }

    [Fact]
    public async Task AddItem_RejectsForeignAndInactiveParticipantsWithoutSaving()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Bar", ["Ana", "Bia"], Arrival);
        var ana = tab.Participants.First().Id;
        await service.SettleAndRemoveParticipantAsync(tab.Id, ana, Arrival);

        await Assert.ThrowsAsync<ArgumentException>(() => service.AddItemAsync(tab.Id, "Suco", 5m, 1, [ana]));
        await Assert.ThrowsAsync<ArgumentException>(() => service.AddItemAsync(tab.Id, "Suco", 5m, 1, [Guid.NewGuid()]));
        await Assert.ThrowsAsync<ArgumentException>(() => service.AddItemAsync(tab.Id, "Suco", -1m, 0, []));
        Assert.Empty((await service.GetByIdAsync(tab.Id))!.Items);
    }

    [Fact]
    public async Task UpdateItems_ChangesOnlySelectedItemsAndRemovesZeroQuantity()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Bar", ["Ana"], Arrival);
        var person = tab.Participants.Single().Id;
        await service.AddItemAsync(tab.Id, "Suco", 5m, 1, [person]);
        await service.AddItemAsync(tab.Id, "Água", 2m, 1, [person]);
        var items = (await service.GetByIdAsync(tab.Id))!.Items.ToArray();

        await service.UpdateItemDescriptionAsync(tab.Id, [items[0].Id], "  Limonada ");
        await service.UpdateItemPriceAsync(tab.Id, items[0].Id, 6m);
        await service.UpdateItemQuantityAsync(tab.Id, items[0].Id, 3);
        await service.UpdateItemQuantityAsync(tab.Id, items[1].Id, 0);

        var updated = Assert.Single((await service.GetByIdAsync(tab.Id))!.Items);
        Assert.Equal("Limonada", updated.Description);
        Assert.Equal(6m, updated.UnitPrice);
        Assert.Equal(3, updated.Quantity);
    }

    [Fact]
    public async Task UpdateItems_RejectsInvalidValuesAndMissingIdsWithoutPartialChanges()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Bar", ["Ana"], Arrival);
        await service.AddItemAsync(tab.Id, "Suco", 5m, 1, [tab.Participants.Single().Id]);
        var item = (await service.GetByIdAsync(tab.Id))!.Items.Single();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.UpdateItemQuantityAsync(tab.Id, item.Id, -1));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.UpdateItemPriceAsync(tab.Id, item.Id, -1m));
        await Assert.ThrowsAsync<ArgumentException>(() => service.UpdateItemDescriptionAsync(tab.Id, [item.Id], " "));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateItemDescriptionAsync(tab.Id, [item.Id, Guid.NewGuid()], "Água"));
        Assert.Equal(item, (await service.GetByIdAsync(tab.Id))!.Items.Single());
    }

    [Fact]
    public async Task AddParticipant_RejectsDuplicateAndBlankNames()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Bar", ["Ana"], Arrival);

        await Assert.ThrowsAsync<ArgumentException>(() => service.AddParticipantAsync(tab.Id, " ana ", Arrival));
        await Assert.ThrowsAsync<ArgumentException>(() => service.AddParticipantAsync(tab.Id, " ", Arrival));
        var updated = await service.AddParticipantAsync(tab.Id, " Bia ", Arrival);

        Assert.Equal(new[] { "Ana", "Bia" }, updated.Participants.Select(person => person.Name));
    }

    [Fact]
    public async Task Settlement_PreservesPaidAmountWhenNewItemsAreAddedAndOnClose()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Bar", ["Ana", "Bia"], Arrival);
        var people = tab.Participants.ToArray();
        await service.AddItemAsync(tab.Id, "Porção", 10.01m, 1, people.Select(person => person.Id).ToArray());

        var paid = await service.SettleAndRemoveParticipantAsync(tab.Id, people[0].Id, Arrival);
        Assert.Equal(5.01m, paid);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SettleAndRemoveParticipantAsync(tab.Id, people[0].Id, Arrival));
        await service.AddItemAsync(tab.Id, "Suco", 3m, 1, [people[1].Id]);
        await service.CloseAsync(tab.Id, Arrival.AddHours(1));

        var closed = (await service.GetByIdAsync(tab.Id))!;
        Assert.True(closed.IsClosed);
        Assert.Equal(5.01m, closed.Participants.Single(person => person.Id == people[0].Id).SettledAmount);
        Assert.Equal(8m, closed.Participants.Single(person => person.Id == people[1].Id).SettledAmount);
        Assert.Equal(closed.Total, closed.Participants.Sum(person => person.SettledAmount));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.CloseAsync(tab.Id, Arrival.AddHours(2)));
    }

    [Fact]
    public async Task Close_RejectsTimeBeforeArrivalAndDoesNotPersist()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Bar", ["Ana"], Arrival);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.CloseAsync(tab.Id, Arrival.AddTicks(-1)));
        Assert.False((await service.GetByIdAsync(tab.Id))!.IsClosed);
    }

    [Fact]
    public async Task ClosedTab_RejectsAllEdits()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Bar", ["Ana"], Arrival);
        var person = tab.Participants.Single().Id;
        await service.AddItemAsync(tab.Id, "Suco", 5m, 1, [person]);
        var item = (await service.GetByIdAsync(tab.Id))!.Items.Single().Id;
        await service.CloseAsync(tab.Id, Arrival);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateItemQuantityAsync(tab.Id, item, 0));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateItemPriceAsync(tab.Id, item, 1m));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UpdateItemDescriptionAsync(tab.Id, [item], "Água"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.AddParticipantAsync(tab.Id, "Bia", Arrival));
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.SettleAndRemoveParticipantAsync(tab.Id, person, Arrival));
    }
}
