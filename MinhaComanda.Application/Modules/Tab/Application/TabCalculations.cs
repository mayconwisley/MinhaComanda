using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda.Modules.Tab.Application;

public static class TabCalculations
{
    public static decimal CalculateParticipantTotal(TabSnapshot tab, Guid participantId)
    {
        decimal total = 0;
        foreach (var item in tab.Items)
        {
            if (!item.ParticipantIds.Contains(participantId)) continue;

            var participantIds = item.ParticipantIds.Order().ToArray();
            if (participantIds.Length == 0) continue;

            var totalCents = decimal.ToInt64(decimal.Round(
                item.UnitPrice * item.Quantity * 100m, 0, MidpointRounding.AwayFromZero));
            var baseCents = totalCents / participantIds.Length;
            var remainder = totalCents % participantIds.Length;
            var participantIndex = Array.BinarySearch(participantIds, participantId);
            total += (baseCents + (participantIndex < remainder ? 1 : 0)) / 100m;
        }

        return total;
    }
}
