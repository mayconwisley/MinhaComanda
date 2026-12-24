namespace MinhaComanda;

internal static class VisitTimeText
{
    public static string Duration(TimeSpan? duration)
    {
        if (duration is not { } value) return "Não informado";
        var minutes = (long)value.TotalMinutes;
        var hours = minutes / 60;
        return hours == 0 ? $"{minutes} min" : $"{hours}h {minutes % 60:D2}min";
    }

    public static string Timestamp(DateTimeOffset? timestamp) =>
        timestamp is { } value ? value.ToLocalTime().ToString("dd/MM/yyyy HH:mm") : "Não informado";
}
