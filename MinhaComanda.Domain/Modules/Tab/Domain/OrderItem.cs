namespace MinhaComanda.Modules.Tab.Domain;

public sealed class OrderItem
{
    private OrderItem(string description, decimal unitPrice, int quantity, IReadOnlyCollection<Guid> participantIds)
    {
        Description = description;
        UnitPrice = unitPrice;
        Quantity = quantity;
        ParticipantIds = participantIds;
    }

    public string Description { get; }
    public decimal UnitPrice { get; }
    public int Quantity { get; }
    public IReadOnlyCollection<Guid> ParticipantIds { get; }
    public decimal Total => UnitPrice * Quantity;

    public static OrderItemResult Create(string? description, decimal unitPrice, int quantity, IEnumerable<Guid>? participantIds)
    {
        var errors = new List<OrderItemError>();
        var normalizedDescription = description?.Trim() ?? string.Empty;
        var participants = participantIds?.Where(id => id != Guid.Empty).Distinct().ToArray() ?? [];

        if (normalizedDescription.Length == 0)
            errors.Add(new("description", "Informe a descrição do item."));
        if (unitPrice < 0)
            errors.Add(new("unitPrice", "O preço unitário não pode ser negativo."));
        if (quantity <= 0)
            errors.Add(new("quantity", "A quantidade deve ser maior que zero."));
        if (participants.Length == 0)
            errors.Add(new("participants", "Selecione ao menos uma pessoa para dividir o item."));

        return errors.Count > 0
            ? OrderItemResult.Failure(errors)
            : OrderItemResult.Success(new OrderItem(normalizedDescription, unitPrice, quantity, participants));
    }
}

public sealed record OrderItemError(string Code, string Message);

public sealed class OrderItemResult
{
    private OrderItemResult(OrderItem? value, IReadOnlyCollection<OrderItemError> errors)
    {
        Value = value;
        Errors = errors;
    }

    public bool IsSuccess => Value is not null;
    public OrderItem? Value { get; }
    public IReadOnlyCollection<OrderItemError> Errors { get; }

    public static OrderItemResult Success(OrderItem item) => new(item, []);
    public static OrderItemResult Failure(IReadOnlyCollection<OrderItemError> errors) => new(null, errors);
}
