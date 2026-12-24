using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda.Modules.Tab.Application;

public sealed record TabItemGroup(IReadOnlyList<OrderItemSnapshot> Batches)
{
    public string Description => Batches[0].Description;
    public long Quantity => Batches.Sum(batch => (long)batch.Quantity);
    public decimal Total => Batches.Sum(batch => batch.UnitPrice * batch.Quantity);
    public bool HasMultiplePrices => Batches.Select(batch => batch.UnitPrice).Distinct().Skip(1).Any();
}

public static class TabItemGroups
{
    public static IReadOnlyList<TabItemGroup> Create(IEnumerable<OrderItemSnapshot> items) =>
        items.GroupBy(item => item.Description.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(group => new TabItemGroup(group.ToArray()))
            .ToArray();
}
