using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda.Modules.Tab.Application;

public interface ITabRepository
{
    Task<IReadOnlyCollection<TabSnapshot>> GetAllAsync(CancellationToken cancellationToken = default);
    Task SaveAsync(TabSnapshot tab, CancellationToken cancellationToken = default);
}

public sealed record DashboardSummary(
    int TabCount,
    int OpenTabCount,
    decimal TotalSpent,
    decimal AveragePerTab,
    IReadOnlyCollection<EstablishmentSpending> Establishments,
    IReadOnlyCollection<PersonSpending> People);

public sealed record EstablishmentSpending(string Name, int Visits, decimal Total, decimal Average);
public sealed record PersonSpending(string Name, int TabCount, decimal Total);

public sealed class TabService(ITabRepository repository)
{
    public Task<IReadOnlyCollection<TabSnapshot>> GetAllAsync(CancellationToken cancellationToken = default) => repository.GetAllAsync(cancellationToken);

    public async Task<TabSnapshot> CreateAsync(string establishment, IEnumerable<string> participantNames, DateTimeOffset arrivedAt, CancellationToken cancellationToken = default)
    {
        var names = participantNames.Select(name => name.Trim()).Where(name => name.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (names.Length == 0) throw new ArgumentException("Adicione ao menos uma pessoa à comanda.");
        var participants = names.Select(name => new ParticipantSnapshot(Guid.NewGuid(), name)).ToArray();
        var tab = new TabSnapshot(Guid.NewGuid(), establishment.Trim(), arrivedAt, null, participants, []);
        await repository.SaveAsync(tab, cancellationToken);
        return tab;
    }

    public async Task AddItemAsync(Guid id, string description, decimal unitPrice, int quantity, IReadOnlyCollection<Guid> participantIds, CancellationToken cancellationToken = default)
    {
        var tab = (await repository.GetAllAsync(cancellationToken)).SingleOrDefault(tab => tab.Id == id)
            ?? throw new InvalidOperationException("Comanda não encontrada.");
        if (tab.IsClosed) throw new InvalidOperationException("Não é possível alterar uma comanda encerrada.");
        if (participantIds.Any(participantId => tab.Participants.All(person => person.Id != participantId || !person.IsActive)))
            throw new ArgumentException("Selecione somente pessoas ativas nesta comanda.", nameof(participantIds));
        var result = OrderItem.Create(description, unitPrice, quantity, participantIds);
        if (!result.IsSuccess) throw new ArgumentException(string.Join(" ", result.Errors.Select(error => error.Message)));
        await repository.SaveAsync(tab with
        {
            Items = tab.Items.Append(new OrderItemSnapshot(Guid.NewGuid(), result.Value!.Description, result.Value.UnitPrice,
                result.Value.Quantity, result.Value.ParticipantIds)).ToArray()
        }, cancellationToken);
    }

    public async Task UpdateItemQuantityAsync(Guid tabId, Guid itemId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity), "A quantidade não pode ser negativa.");
        var tab = (await repository.GetAllAsync(cancellationToken)).SingleOrDefault(tab => tab.Id == tabId)
            ?? throw new InvalidOperationException("Comanda não encontrada.");
        if (tab.IsClosed) throw new InvalidOperationException("Não é possível alterar uma comanda encerrada.");

        var item = tab.Items.SingleOrDefault(item => item.Id == itemId)
            ?? throw new InvalidOperationException("Item não encontrado.");
        var items = quantity == 0
            ? tab.Items.Where(existing => existing.Id != itemId).ToArray()
            : tab.Items.Select(existing => existing.Id == itemId ? existing with { Quantity = quantity } : existing).ToArray();
        await repository.SaveAsync(tab with { Items = items }, cancellationToken);
    }

    public async Task UpdateItemPriceAsync(Guid tabId, Guid itemId, decimal unitPrice, CancellationToken cancellationToken = default)
    {
        if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice), "O preço não pode ser negativo.");
        var tab = (await repository.GetAllAsync(cancellationToken)).SingleOrDefault(tab => tab.Id == tabId)
            ?? throw new InvalidOperationException("Comanda não encontrada.");
        if (tab.IsClosed) throw new InvalidOperationException("Não é possível alterar uma comanda encerrada.");
        if (tab.Items.All(item => item.Id != itemId)) throw new InvalidOperationException("Item não encontrado.");

        await repository.SaveAsync(tab with
        {
            Items = tab.Items.Select(item => item.Id == itemId ? item with { UnitPrice = unitPrice } : item).ToArray()
        }, cancellationToken);
    }

    public async Task<TabSnapshot> AddParticipantAsync(Guid id, string name, CancellationToken cancellationToken = default)
    {
        var tab = (await repository.GetAllAsync(cancellationToken)).SingleOrDefault(tab => tab.Id == id)
            ?? throw new InvalidOperationException("Comanda não encontrada.");
        if (tab.IsClosed) throw new InvalidOperationException("Não é possível alterar uma comanda encerrada.");

        var normalizedName = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName))
            throw new ArgumentException("Informe o nome da pessoa.", nameof(name));
        if (tab.Participants.Any(person => person.IsActive && string.Equals(person.Name, normalizedName, StringComparison.CurrentCultureIgnoreCase)))
            throw new ArgumentException("Essa pessoa já está cadastrada na comanda.", nameof(name));

        var updated = tab with
        {
            Participants = tab.Participants.Append(new ParticipantSnapshot(Guid.NewGuid(), normalizedName)).ToArray()
        };
        await repository.SaveAsync(updated, cancellationToken);
        return updated;
    }

    public async Task<decimal> SettleAndRemoveParticipantAsync(Guid tabId, Guid participantId, CancellationToken cancellationToken = default)
    {
        var tab = (await repository.GetAllAsync(cancellationToken)).SingleOrDefault(tab => tab.Id == tabId)
            ?? throw new InvalidOperationException("Comanda não encontrada.");
        if (tab.IsClosed) throw new InvalidOperationException("Não é possível alterar uma comanda encerrada.");

        var participant = tab.Participants.SingleOrDefault(person => person.Id == participantId)
            ?? throw new InvalidOperationException("Pessoa não encontrada.");
        if (!participant.IsActive) throw new InvalidOperationException("Essa pessoa já encerrou sua participação.");

        var amountDue = CalculateParticipantTotal(tab, participantId) - participant.SettledAmount;
        if (amountDue < 0) throw new InvalidOperationException("O valor quitado não pode ser maior que o consumo da pessoa.");

        var updatedParticipants = tab.Participants
            .Select(person => person.Id == participantId
                ? person with { SettledAmount = person.SettledAmount + amountDue, IsActive = false }
                : person)
            .ToArray();
        await repository.SaveAsync(tab with { Participants = updatedParticipants }, cancellationToken);
        return amountDue;
    }

    public static decimal CalculateParticipantTotal(TabSnapshot tab, Guid participantId)
    {
        return tab.Items
            .Where(item => item.ParticipantIds.Contains(participantId))
            .Sum(item =>
            {
                var totalCents = decimal.ToInt64(decimal.Round(item.UnitPrice * item.Quantity * 100m, 0, MidpointRounding.AwayFromZero));
                var participantIds = item.ParticipantIds.Order().ToArray();
                if (participantIds.Length == 0) return 0m;
                var baseCents = totalCents / participantIds.Length;
                var remainder = totalCents % participantIds.Length;
                var index = Array.IndexOf(participantIds, participantId);
                return (baseCents + (index < remainder ? 1 : 0)) / 100m;
            });
    }

    public async Task CloseAsync(Guid id, DateTimeOffset closedAt, CancellationToken cancellationToken = default)
    {
        var tab = (await repository.GetAllAsync(cancellationToken)).SingleOrDefault(tab => tab.Id == id)
            ?? throw new InvalidOperationException("Comanda não encontrada.");
        if (tab.IsClosed) throw new InvalidOperationException("Esta comanda já está encerrada.");
        if (closedAt < tab.ArrivedAt) throw new ArgumentOutOfRangeException(nameof(closedAt), "O encerramento não pode ser anterior à chegada.");
        await repository.SaveAsync(tab with { ClosedAt = closedAt }, cancellationToken);
    }

    public async Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var tabs = await repository.GetAllAsync(cancellationToken);
        var establishments = tabs.GroupBy(tab => tab.EstablishmentName, StringComparer.CurrentCultureIgnoreCase)
            .Select(group => new EstablishmentSpending(group.Key, group.Count(), group.Sum(tab => tab.Total), group.Sum(tab => tab.Total) / group.Count()))
            .OrderByDescending(item => item.Total).ToArray();

        var people = tabs.SelectMany(tab => tab.Participants.Select(person => new
            {
                person.Name,
                tab.Id,
                Amount = CalculateParticipantTotal(tab, person.Id)
            }))
            .GroupBy(person => person.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(group => new PersonSpending(group.Key, group.Select(person => person.Id).Distinct().Count(), group.Sum(person => person.Amount)))
            .OrderByDescending(person => person.Total).ToArray();

        var total = tabs.Sum(tab => tab.Total);
        return new DashboardSummary(tabs.Count, tabs.Count(tab => !tab.IsClosed), total,
            tabs.Count == 0 ? 0 : total / tabs.Count, establishments, people);
    }
}
