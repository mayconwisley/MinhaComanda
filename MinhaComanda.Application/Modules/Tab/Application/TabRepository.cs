using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda.Modules.Tab.Application;

public interface ITabRepository
{
    Task<IReadOnlyCollection<TabSnapshot>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<TabSnapshot?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task SaveAsync(TabSnapshot tab, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
public sealed record DashboardSummary(
    int TabCount,
    int OpenTabCount,
    decimal TotalSpent,
    decimal AveragePerTab,
    IReadOnlyCollection<EstablishmentSpending> Establishments,
    IReadOnlyCollection<PersonSpending> People);

public sealed record EstablishmentSpending(
    string Name, int Visits, decimal Total, decimal Average,
    TimeSpan? AverageStay = null, int TimedVisits = 0);
public sealed record PersonSpending(string Name, int TabCount, decimal Total);

public sealed class TabService(ITabRepository repository)
{
    public Task<IReadOnlyCollection<TabSnapshot>> GetAllAsync(CancellationToken cancellationToken = default) => repository.GetAllAsync(cancellationToken);
    public Task<TabSnapshot?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => repository.GetByIdAsync(id, cancellationToken);
    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => repository.DeleteAsync(id, cancellationToken);

    public async Task<TabSnapshot> CreateAsync(string establishment, IEnumerable<string> participantNames, DateTimeOffset arrivedAt, CancellationToken cancellationToken = default)
    {
        var names = participantNames.Select(name => name.Trim()).Where(name => name.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (names.Length == 0) throw new ArgumentException("Adicione ao menos uma pessoa à comanda.");
        var participants = names.Select(name => new ParticipantSnapshot(Guid.CreateVersion7(), name, ArrivedAt: arrivedAt)).ToArray();
        var tab = new TabSnapshot(Guid.CreateVersion7(), establishment.Trim(), arrivedAt, null, participants, []);
        await repository.SaveAsync(tab, cancellationToken);
        return tab;
    }

    public async Task AddItemAsync(Guid id, string description, decimal unitPrice, int quantity, IReadOnlyCollection<Guid> participantIds, CancellationToken cancellationToken = default)
    {
        var tab = await GetRequiredTabAsync(id, cancellationToken);
        if (tab.IsClosed) throw new InvalidOperationException("Não é possível alterar uma comanda encerrada.");
        if (participantIds.Any(participantId => tab.Participants.All(person => person.Id != participantId || !person.IsActive)))
            throw new ArgumentException("Selecione somente pessoas ativas nesta comanda.", nameof(participantIds));
        var result = OrderItem.Create(description, unitPrice, quantity, participantIds);
        if (!result.IsSuccess) throw new ArgumentException(string.Join(" ", result.Errors.Select(error => error.Message)));
        await repository.SaveAsync(tab with
        {
            Items = tab.Items.Append(new OrderItemSnapshot(Guid.CreateVersion7(), result.Value!.Description, result.Value.UnitPrice,
                result.Value.Quantity, result.Value.ParticipantIds)).ToArray()
        }, cancellationToken);
    }

    public async Task UpdateItemQuantityAsync(Guid tabId, Guid itemId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity < 0) throw new ArgumentOutOfRangeException(nameof(quantity), "A quantidade não pode ser negativa.");
        var tab = await GetRequiredTabAsync(tabId, cancellationToken);
        if (tab.IsClosed) throw new InvalidOperationException("Não é possível alterar uma comanda encerrada.");

        if (tab.Items.All(existing => existing.Id != itemId))
            throw new InvalidOperationException("Item não encontrado.");
        var items = quantity == 0
            ? tab.Items.Where(existing => existing.Id != itemId).ToArray()
            : tab.Items.Select(existing => existing.Id == itemId ? existing with { Quantity = quantity } : existing).ToArray();
        await repository.SaveAsync(tab with { Items = items }, cancellationToken);
    }

    public Task UpdateItemPriceAsync(Guid tabId, Guid itemId, decimal unitPrice, CancellationToken cancellationToken = default) =>
        UpdateItemPricesAsync(tabId, [itemId], unitPrice, cancellationToken);

    public async Task UpdateItemPricesAsync(Guid tabId, IReadOnlyCollection<Guid> itemIds, decimal unitPrice, CancellationToken cancellationToken = default)
    {
        if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice), "O preço não pode ser negativo.");
        var ids = itemIds.Distinct().ToHashSet();
        if (ids.Count == 0 || ids.Contains(Guid.Empty)) throw new ArgumentException("Selecione itens válidos.", nameof(itemIds));
        var tab = await GetRequiredTabAsync(tabId, cancellationToken);
        if (tab.IsClosed) throw new InvalidOperationException("Não é possível alterar uma comanda encerrada.");
        if (tab.Items.Count(item => ids.Contains(item.Id)) != ids.Count) throw new InvalidOperationException("Item não encontrado.");
        var settledIds = tab.Participants.Where(person => !person.IsActive).Select(person => person.Id).ToHashSet();
        if (tab.Items.Any(item => ids.Contains(item.Id) && item.UnitPrice != unitPrice && item.ParticipantIds.Any(settledIds.Contains)))
            throw new InvalidOperationException("O item inclui uma pessoa que já quitou. Seu preço deve ser preservado.");

        var updated = tab with
        {
            Items = tab.Items.Select(item => ids.Contains(item.Id) ? item with { UnitPrice = unitPrice } : item).ToArray()
        };
        await repository.SaveAsync(updated, cancellationToken);
    }

    public async Task UpdateItemDescriptionAsync(Guid tabId, IReadOnlyCollection<Guid> itemIds, string? description, CancellationToken cancellationToken = default)
    {
        var normalizedDescription = description?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedDescription))
            throw new ArgumentException("Informe o nome do item.", nameof(description));

        var ids = itemIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (ids.Length == 0)
            throw new ArgumentException("Selecione ao menos um item para editar.", nameof(itemIds));

        var tab = await GetRequiredTabAsync(tabId, cancellationToken);
        if (tab.IsClosed) throw new InvalidOperationException("Não é possível alterar uma comanda encerrada.");

        var selectedItems = tab.Items.Where(item => ids.Contains(item.Id)).ToArray();
        if (selectedItems.Length != ids.Length)
            throw new InvalidOperationException("Item não encontrado.");

        await repository.SaveAsync(tab with
        {
            Items = tab.Items.Select(item => ids.Contains(item.Id)
                ? item with { Description = normalizedDescription }
                : item).ToArray()
        }, cancellationToken);
    }

    public async Task<TabSnapshot> AddParticipantAsync(Guid id, string name, DateTimeOffset arrivedAt, CancellationToken cancellationToken = default)
    {
        var tab = await GetRequiredTabAsync(id, cancellationToken);
        if (tab.IsClosed) throw new InvalidOperationException("Não é possível alterar uma comanda encerrada.");
        if (arrivedAt < tab.ArrivedAt)
            throw new ArgumentOutOfRangeException(nameof(arrivedAt), "A chegada da pessoa não pode ser anterior à chegada da comanda.");

        var normalizedName = name?.Trim();
        if (string.IsNullOrWhiteSpace(normalizedName))
            throw new ArgumentException("Informe o nome da pessoa.", nameof(name));
        if (tab.Participants.Any(person => person.IsActive && string.Equals(person.Name, normalizedName, StringComparison.CurrentCultureIgnoreCase)))
            throw new ArgumentException("Essa pessoa já está cadastrada na comanda.", nameof(name));

        var updated = tab with
        {
            Participants = tab.Participants.Append(new ParticipantSnapshot(Guid.CreateVersion7(), normalizedName, ArrivedAt: arrivedAt)).ToArray()
        };
        await repository.SaveAsync(updated, cancellationToken);
        return updated;
    }

    public async Task<decimal> SettleAndRemoveParticipantAsync(Guid tabId, Guid participantId, DateTimeOffset departedAt, CancellationToken cancellationToken = default)
    {
        var tab = await GetRequiredTabAsync(tabId, cancellationToken);
        if (tab.IsClosed) throw new InvalidOperationException("Não é possível alterar uma comanda encerrada.");

        var participant = tab.Participants.SingleOrDefault(person => person.Id == participantId)
            ?? throw new InvalidOperationException("Pessoa não encontrada.");
        if (!participant.IsActive) throw new InvalidOperationException("Essa pessoa já encerrou sua participação.");
        if (departedAt < (participant.ArrivedAt ?? tab.ArrivedAt))
            throw new ArgumentOutOfRangeException(nameof(departedAt), "A saída não pode ser anterior à chegada.");

        var amountDue = TabCalculations.CalculateParticipantTotal(tab, participantId) - participant.SettledAmount;
        if (amountDue < 0) throw new InvalidOperationException("O valor quitado não pode ser maior que o consumo da pessoa.");

        var updatedParticipants = tab.Participants
            .Select(person => person.Id == participantId
                ? person with { SettledAmount = person.SettledAmount + amountDue, IsActive = false, DepartedAt = departedAt }
                : person)
            .ToArray();
        await repository.SaveAsync(tab with { Participants = updatedParticipants }, cancellationToken);
        return amountDue;
    }

    public async Task CloseAsync(Guid id, DateTimeOffset closedAt, CancellationToken cancellationToken = default)
    {
        var tab = await GetRequiredTabAsync(id, cancellationToken);
        if (tab.IsClosed) throw new InvalidOperationException("Esta comanda já está encerrada.");
        if (closedAt < tab.ArrivedAt) throw new ArgumentOutOfRangeException(nameof(closedAt), "O encerramento não pode ser anterior à chegada.");
        if (tab.Participants.Any(person => person.ArrivedAt > closedAt || person.DepartedAt > closedAt))
            throw new ArgumentOutOfRangeException(nameof(closedAt), "O encerramento não pode ser anterior à chegada ou saída de uma pessoa.");

        var participantTotals = TabCalculations.CalculateParticipantTotals(tab);
        var settledParticipants = tab.Participants
            .Select(person => person with
            {
                SettledAmount = participantTotals[person.Id],
                DepartedAt = person.IsActive ? closedAt : person.DepartedAt,
                IsActive = false
            })
            .ToArray();
        await repository.SaveAsync(tab with { ClosedAt = closedAt, Participants = settledParticipants }, cancellationToken);
    }

    public async Task<DashboardSummary> GetDashboardAsync(CancellationToken cancellationToken = default)
    {
        var tabs = await repository.GetAllAsync(cancellationToken);
        var establishments = tabs.GroupBy(tab => tab.EstablishmentName, StringComparer.CurrentCultureIgnoreCase)
            .Select(group => new EstablishmentSpending(group.Key, group.Count(), group.Sum(tab => tab.Total), group.Sum(tab => tab.Total) / group.Count()))
            .OrderByDescending(item => item.Total).ToArray();

        var people = tabs.SelectMany(tab =>
            {
                var participantTotals = TabCalculations.CalculateParticipantTotals(tab);
                return tab.Participants.Select(person => new
                {
                    person.Name,
                    tab.Id,
                    Amount = participantTotals[person.Id]
                });
            })
            .GroupBy(person => person.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(group => new PersonSpending(group.Key, group.Select(person => person.Id).Distinct().Count(), group.Sum(person => person.Amount)))
            .OrderByDescending(person => person.Total).ToArray();

        var total = tabs.Sum(tab => tab.Total);
        var tabsWithItemsCount = tabs.Count(tab => tab.Items.Count > 0);
        return new DashboardSummary(tabs.Count, tabs.Count(tab => !tab.IsClosed), total,
            tabsWithItemsCount == 0 ? 0 : total / tabsWithItemsCount, establishments, people);
    }

    private async Task<TabSnapshot> GetRequiredTabAsync(Guid id, CancellationToken cancellationToken) =>
        await repository.GetByIdAsync(id, cancellationToken)
        ?? throw new InvalidOperationException("Comanda não encontrada.");
}
