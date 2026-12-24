using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda.Modules.Tab.Application;

public static class TabCalculations
{
    public static decimal CalculateParticipantTotal(TabSnapshot tab, Guid participantId)
    {
        var totals = CalculateParticipantTotals(tab);
        return totals.TryGetValue(participantId, out var total) ? total : 0m;
    }

    public static IReadOnlyDictionary<Guid, decimal> CalculateParticipantTotals(TabSnapshot tab)
    {
        ArgumentNullException.ThrowIfNull(tab);

        var participantsById = tab.Participants.ToDictionary(person => person.Id);
        var participantOrder = tab.Participants
            .Select(person => person.Id)
            .Distinct()
            .Select((id, index) => (Id: id, Index: index))
            .ToDictionary(person => person.Id, person => person.Index);
        var participantIds = participantOrder.Keys.OrderBy(id => id).ToArray();
        var exactCentsByParticipant = participantIds.ToDictionary(id => id, _ => 0m);
        long tabTotalCents = 0;

        foreach (var item in tab.Items)
        {
            var itemParticipantIds = item.ParticipantIds
                .Where(exactCentsByParticipant.ContainsKey)
                .Distinct()
                .OrderBy(id => id)
                .ToArray();

            if (itemParticipantIds.Length == 0) continue;

            var itemTotalCents = decimal.ToInt64(decimal.Round(
                item.UnitPrice * item.Quantity * 100m, 0, MidpointRounding.AwayFromZero));
            tabTotalCents += itemTotalCents;

            var exactShareInCents = itemTotalCents / (decimal)itemParticipantIds.Length;
            foreach (var participantId in itemParticipantIds)
                exactCentsByParticipant[participantId] += exactShareInCents;
        }

        var fixedCentsByParticipant = tab.Participants
            .Where(person => !person.IsActive)
            .ToDictionary(person => person.Id, person => decimal.ToInt64(decimal.Round(
                person.SettledAmount * 100m, 0, MidpointRounding.AwayFromZero)));
        var fixedCents = fixedCentsByParticipant.Values.Sum();
        var activeParticipantIds = participantIds
            .Where(id => participantsById[id].IsActive)
            .ToArray();

        if (activeParticipantIds.Length == 0)
            return fixedCentsByParticipant.ToDictionary(pair => pair.Key, pair => pair.Value / 100m);

        var activeTotalCents = tabTotalCents - fixedCents;
        var exactActiveTotalCents = activeParticipantIds.Sum(id => exactCentsByParticipant[id]);
        var adjustmentPerActiveParticipant =
            (activeTotalCents - exactActiveTotalCents) / activeParticipantIds.Length;

        var allocatedCents = activeParticipantIds
            .Select(id =>
            {
                var adjustedExactCents = exactCentsByParticipant[id] + adjustmentPerActiveParticipant;
                var wholeCents = decimal.Floor(adjustedExactCents);
                return new RoundedShare(id, decimal.ToInt64(wholeCents), adjustedExactCents - wholeCents);
            })
            .ToArray();

        var centsToDistribute = activeTotalCents - allocatedCents.Sum(share => share.Cents);
        var extraCentRecipients = allocatedCents
            .OrderByDescending(share => share.FractionalCent)
            .ThenBy(share => participantOrder[share.ParticipantId])
            .Take(checked((int)centsToDistribute))
            .Select(share => share.ParticipantId)
            .ToHashSet();

        var totals = fixedCentsByParticipant.ToDictionary(pair => pair.Key, pair => pair.Value / 100m);
        foreach (var share in allocatedCents)
            totals[share.ParticipantId] = (share.Cents + (extraCentRecipients.Contains(share.ParticipantId) ? 1 : 0)) / 100m;

        return totals;
    }

    private sealed record RoundedShare(Guid ParticipantId, long Cents, decimal FractionalCent);
}
