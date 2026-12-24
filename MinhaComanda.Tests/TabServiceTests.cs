using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;
using Xunit;

namespace MinhaComanda.Tests;

public sealed class TabServiceTests
{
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
    public async Task ClosedTab_RejectsAdditionalItems()
    {
        var service = new TabService(new InMemoryTabRepository());
        var tab = await service.CreateAsync("Lanchonete", ["Ana"], DateTimeOffset.UtcNow);
        await service.CloseAsync(tab.Id, DateTimeOffset.UtcNow.AddMinutes(30));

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

        public Task SaveAsync(TabSnapshot tab, CancellationToken cancellationToken = default)
        {
            _tabs[tab.Id] = tab;
            return Task.CompletedTask;
        }
    }
}
