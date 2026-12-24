namespace MinhaComanda.Modules.Tab.Application;

public readonly record struct DashboardListWindow(int VisibleCount, bool CanScroll)
{
    public const int MaximumVisibleCount = 5;

    public static DashboardListWindow ForCount(int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        return new(Math.Min(count, MaximumVisibleCount), count > MaximumVisibleCount);
    }
}
