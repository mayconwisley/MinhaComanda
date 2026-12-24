using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda.Modules.Tab.Application;

public sealed record ItemParticipationGroup(int Quantity, IReadOnlyCollection<Guid> ParticipantIds);

public static class ItemParticipationGroups
{
    public static IReadOnlyList<ItemParticipationGroup> Create(IEnumerable<OrderItemSnapshot> items) =>
        items.GroupBy(item => string.Join(",", item.ParticipantIds.Distinct().Order()))
            .Select(group => new ItemParticipationGroup(
                group.Sum(item => item.Quantity),
                group.First().ParticipantIds.Distinct().Order().ToArray()))
            .ToArray();
}
