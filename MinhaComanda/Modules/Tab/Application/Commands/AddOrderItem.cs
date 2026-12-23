namespace MinhaComanda.Modules.Tab.Application.Commands;

// Placeholder for the first vertical slice: command and handler will be added with persistence.
public sealed record AddOrderItem(string Description, decimal UnitPrice, int Quantity, IReadOnlyCollection<Guid> ParticipantIds);
