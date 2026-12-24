namespace MinhaComanda.Modules.Tab.Domain;

public sealed record TabSnapshot(
    Guid Id,
    string EstablishmentName,
    DateTimeOffset ArrivedAt,
    DateTimeOffset? ClosedAt,
    IReadOnlyCollection<ParticipantSnapshot> Participants,
    IReadOnlyCollection<OrderItemSnapshot> Items)
{
    public bool IsClosed => ClosedAt.HasValue;
    public decimal Total => Items.Sum(item => item.UnitPrice * item.Quantity);
}

public sealed record ParticipantSnapshot(
    Guid Id,
    string Name,
    decimal SettledAmount = 0m,
    bool IsActive = true,
    DateTimeOffset? ArrivedAt = null,
    DateTimeOffset? DepartedAt = null);
public sealed record OrderItemSnapshot(Guid Id, string Description, decimal UnitPrice, int Quantity, IReadOnlyCollection<Guid> ParticipantIds);
