using MinhaComanda.Modules.Tab.Application;

namespace MinhaComanda;

public partial class DashboardScrollList : ContentView
{
    private readonly List<View> _measuredCards = [];

    public DashboardScrollList()
    {
        InitializeComponent();
    }

    internal void SetCards(IEnumerable<View> cards)
    {
        foreach (var card in _measuredCards) card.SizeChanged -= OnCardSizeChanged;
        _measuredCards.Clear();
        Cards.Children.Clear();

        var entries = cards.ToArray();
        var window = DashboardListWindow.ForCount(entries.Length);
        foreach (var card in entries) Cards.Children.Add(card);

        ScrollArea.Orientation = window.CanScroll ? ScrollOrientation.Vertical : ScrollOrientation.Neither;
        ScrollArea.VerticalScrollBarVisibility = window.CanScroll ? ScrollBarVisibility.Always : ScrollBarVisibility.Never;
        ScrollHint.IsVisible = window.CanScroll;
        ScrollArea.HeightRequest = window.CanScroll ? 420 : -1;

        if (!window.CanScroll) return;
        foreach (var card in entries.Take(window.VisibleCount))
        {
            _measuredCards.Add(card);
            card.SizeChanged += OnCardSizeChanged;
        }
        UpdateViewportHeight();
        _ = ScrollArea.ScrollToAsync(0, 0, false);
    }

    private void OnCardSizeChanged(object? sender, EventArgs e) => UpdateViewportHeight();

    private void UpdateViewportHeight()
    {
        if (_measuredCards.Count == 0 || _measuredCards.Any(card => card.Height <= 0)) return;
        var height = _measuredCards.Sum(card => card.Height) + Cards.Spacing * (_measuredCards.Count - 1);
        if (Math.Abs(ScrollArea.HeightRequest - height) > 1) ScrollArea.HeightRequest = height;
    }
}
