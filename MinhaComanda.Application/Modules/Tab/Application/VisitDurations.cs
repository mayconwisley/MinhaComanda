using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda.Modules.Tab.Application;

public static class VisitDurations
{
    public static TimeSpan? ForTab(TabSnapshot tab, DateTimeOffset now) =>
        Elapsed(tab.ArrivedAt, tab.ClosedAt ?? now);

    public static TimeSpan? ForParticipant(ParticipantSnapshot participant, DateTimeOffset now, DateTimeOffset? tabClosedAt = null)
    {
        if (participant.ArrivedAt is not { } arrival) return null;
        var end = participant.DepartedAt ?? (participant.IsActive ? tabClosedAt ?? now : null);
        return end is { } departure ? Elapsed(arrival, departure) : null;
    }

    public static TimeSpan? Average(IEnumerable<TimeSpan?> durations)
    {
        var known = durations.Where(duration => duration.HasValue).Select(duration => duration!.Value.Ticks).ToArray();
        return known.Length == 0 ? null : TimeSpan.FromTicks((long)known.Average(ticks => (decimal)ticks));
    }

    private static TimeSpan? Elapsed(DateTimeOffset start, DateTimeOffset end) =>
        end >= start ? end - start : null;
}
