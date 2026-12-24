namespace MinhaComanda.Modules.Tab.Domain;

public sealed class Tab
{
    private readonly List<OrderItem> _items = [];

    private Tab(Guid id, string establishmentName, DateTimeOffset arrivedAt, IReadOnlyCollection<Guid> participantIds)
    {
        Id = id;
        EstablishmentName = establishmentName;
        ArrivedAt = arrivedAt;
        ParticipantIds = participantIds;
    }

    public Guid Id { get; }
    public string EstablishmentName { get; }
    public DateTimeOffset ArrivedAt { get; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public bool IsClosed => ClosedAt.HasValue;
    public IReadOnlyCollection<Guid> ParticipantIds { get; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();
    public decimal Total => _items.Sum(item => item.Total);

    public static Tab Create(string? establishmentName, DateTimeOffset arrivedAt, IEnumerable<Guid> participantIds)
    {
        var name = establishmentName?.Trim();
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("Informe o nome do estabelecimento.", nameof(establishmentName));
        var participants = participantIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (participants.Length == 0) throw new ArgumentException("Adicione ao menos uma pessoa à comanda.", nameof(participantIds));
        return new Tab(Guid.CreateVersion7(), name, arrivedAt, participants);
    }

    public void AddItem(OrderItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        EnsureOpen();
        if (item.ParticipantIds.Any(id => !ParticipantIds.Contains(id)))
            throw new InvalidOperationException("O item contém participantes que não pertencem à comanda.");
        _items.Add(item);
    }

    public void Close(DateTimeOffset closedAt)
    {
        EnsureOpen();
        if (closedAt < ArrivedAt) throw new ArgumentOutOfRangeException(nameof(closedAt), "O encerramento não pode ser anterior à chegada.");
        ClosedAt = closedAt;
    }

    private void EnsureOpen()
    {
        if (IsClosed) throw new InvalidOperationException("A comanda já foi encerrada.");
    }
}

