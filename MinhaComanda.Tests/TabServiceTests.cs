using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;
using Xunit;

namespace MinhaComanda.Tests;

public sealed partial class TabServiceTests
{
    [Fact]
    public async Task DeleteAsync_RemovesOnlyRequestedTab()
    {
        var service = new TabService(new InMemoryTabRepository());
        var deleted = await service.CreateAsync("Café", ["Ana"], DateTimeOffset.UnixEpoch);
        var retained = await service.CreateAsync("Bar", ["Bia"], DateTimeOffset.UnixEpoch);

        Assert.True(await service.DeleteAsync(deleted.Id));
        Assert.Null(await service.GetByIdAsync(deleted.Id));
        Assert.NotNull(await service.GetByIdAsync(retained.Id));
        Assert.False(await service.DeleteAsync(deleted.Id));
    }

    [Fact]
    public async Task Dashboard_GroupsEstablishmentsAndSplitsByItemParticipants()
    {
        var repository = new InMemoryTabRepository();
        var service = new TabService(repository);
        var tab = await service.CreateAsync("Lanchonete", ["Ana", "Bia"], DateTimeOffset.Parse("2026-12-23T18:00:00Z"));
        await service.AddItemAsync(tab.Id, "Suco", 10m, 1, [tab.Participants.Single(person => person.Name == "Ana").Id]);
        await service.AddItemAsync(tab.Id, "Porção", 10m, 1, tab.Participants.Select(person => person.Id).ToArray());

        var dashboard = await service.GetDashboardAsync();

        Assert.Equal(20m, dashboard.TotalSpent);
        Assert.Equal(15m, dashboard.People.Single(person => person.Name == "Ana").Total);
        Assert.Equal(5m, dashboard.People.Single(person => person.Name == "Bia").Total);
        Assert.Equal(1, dashboard.Establishments.Single().Visits);
    }

    [Fact]
    public async Task Dashboard_AveragePerTab_ExcludesTabsWithoutItems()
    {
        var service = new TabService(new InMemoryTabRepository());
        var spentTab = await service.CreateAsync("Restaurante", ["Ana"], DateTimeOffset.UnixEpoch);
        await service.AddItemAsync(spentTab.Id, "Jantar", 165.73m, 1, [spentTab.Participants.Single().Id]);
        await service.CreateAsync("Café", ["Bia"], DateTimeOffset.UnixEpoch.AddMinutes(1));

        var dashboard = await service.GetDashboardAsync();

        Assert.Equal(2, dashboard.TabCount);
        Assert.Equal(165.73m, dashboard.TotalSpent);
        Assert.Equal(165.73m, dashboard.AveragePerTab);
    }

    [Fact]
    public async Task Dashboard_AveragePerTab_IsZeroWhenAllTabsAreEmpty()
    {
        var service = new TabService(new InMemoryTabRepository());
        await service.CreateAsync("Restaurante", ["Ana"], DateTimeOffset.UnixEpoch);

        var dashboard = await service.GetDashboardAsync();

        Assert.Equal(0m, dashboard.AveragePerTab);
    }

    [Fact]
    public async Task ClosedTab_RejectsAdditionalItems()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Lanchonete", ["Ana"], DateTimeOffset.UnixEpoch);
        await service.CloseAsync(tab.Id, DateTimeOffset.UnixEpoch.AddMinutes(30));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.AddItemAsync(tab.Id, "Suco", 5m, 1, [tab.Participants.Single().Id]));
    }

    private sealed class InMemoryTabRepository : ITabRepository
    {
        private readonly Dictionary<Guid, TabSnapshot> _tabs = [];

        public Task<IReadOnlyCollection<TabSnapshot>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyCollection<TabSnapshot>>(_tabs.Values.ToArray());

        public Task<TabSnapshot?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_tabs.GetValueOrDefault(id));

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_tabs.Remove(id));

        public Task SaveAsync(TabSnapshot tab, CancellationToken cancellationToken = default)
        {
            _tabs[tab.Id] = tab;
            return Task.CompletedTask;
        }
    }
}
