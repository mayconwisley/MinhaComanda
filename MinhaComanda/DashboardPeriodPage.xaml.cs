using MinhaComanda.Modules.Tab.Application;

namespace MinhaComanda;

public partial class DashboardPeriodPage : ContentPage
{
    private readonly TaskCompletionSource<DashboardPeriodPreset?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private DashboardPeriodPreset _selected;
    private bool _isClosing;

    private DashboardPeriodPage(DashboardPeriodPreset selected)
    {
        InitializeComponent();
        _selected = selected;
        UpdateOptions();
    }

    internal static async Task<DashboardPeriodPreset?> ShowAsync(INavigation navigation, DashboardPeriodPreset selected)
    {
        var page = new DashboardPeriodPage(selected);
        await navigation.PushModalAsync(page);
        return await page._completion.Task;
    }

    internal static string GetTitle(DashboardPeriodPreset preset) => preset switch
    {
        DashboardPeriodPreset.CurrentMonth => "Este mês",
        DashboardPeriodPreset.PreviousMonth => "Mês anterior",
        DashboardPeriodPreset.Last30Days => "Últimos 30 dias",
        DashboardPeriodPreset.AllTime => "Todo o período",
        _ => throw new ArgumentOutOfRangeException(nameof(preset))
    };

    protected override bool OnBackButtonPressed()
    {
        _ = CloseAsync(null);
        return true;
    }

    private void OnOptionClicked(object? sender, EventArgs e)
    {
        if (sender is not Button { CommandParameter: string value } || !Enum.TryParse<DashboardPeriodPreset>(value, out var preset)) return;
        _selected = preset;
        UpdateOptions();
    }

    private void UpdateOptions()
    {
        UpdateOption(CurrentMonthButton, DashboardPeriodPreset.CurrentMonth);
        UpdateOption(PreviousMonthButton, DashboardPeriodPreset.PreviousMonth);
        UpdateOption(Last30DaysButton, DashboardPeriodPreset.Last30Days);
        UpdateOption(AllTimeButton, DashboardPeriodPreset.AllTime);
    }

    private void UpdateOption(Button button, DashboardPeriodPreset preset)
    {
        var selected = preset == _selected;
        var dark = Application.Current?.RequestedTheme == AppTheme.Dark;
        button.Text = (selected ? "✓  " : "") + GetTitle(preset);
        button.CornerRadius = 13;
        button.Padding = new Thickness(16, 13);
        button.BackgroundColor = Color.FromArgb(selected ? (dark ? "#252B49" : "#EEF2FF") : (dark ? "#1B2438" : "#F8FAFC"));
        button.TextColor = Color.FromArgb(selected ? (dark ? "#C7D2FE" : "#4338CA") : (dark ? "#F1F5F9" : "#172033"));
        button.FontAttributes = selected ? FontAttributes.Bold : FontAttributes.None;
        SemanticProperties.SetDescription(button, GetTitle(preset) + (selected ? ", selecionado" : ", não selecionado"));
    }

    private async void OnCancelClicked(object? sender, EventArgs e) => await CloseAsync(null);
    private async void OnApplyClicked(object? sender, EventArgs e) => await CloseAsync(_selected);

    private async Task CloseAsync(DashboardPeriodPreset? selected)
    {
        if (_isClosing) return;
        _isClosing = true;
        await Navigation.PopModalAsync();
        _completion.TrySetResult(selected);
    }
}
