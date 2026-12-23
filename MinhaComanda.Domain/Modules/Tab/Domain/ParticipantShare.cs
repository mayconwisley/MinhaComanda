namespace MinhaComanda.Modules.Tab.Domain;

public static class ParticipantShare
{
    public static IReadOnlyDictionary<Guid, decimal> Split(OrderItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        var participants = item.ParticipantIds.Order().ToArray();
        var totalCents = decimal.ToInt64(decimal.Round(item.Total * 100m, 0, MidpointRounding.AwayFromZero));
        var baseCents = totalCents / participants.Length;
        var extraCents = totalCents % participants.Length;

        return participants
            .Select((id, index) => new KeyValuePair<Guid, decimal>(id, (baseCents + (index < extraCents ? 1 : 0)) / 100m))
            .ToDictionary(pair => pair.Key, pair => pair.Value);
    }
}
