using System.Globalization;
using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda;

public partial class CloseTabPage : ContentPage
{
    private readonly TaskCompletionSource<bool> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _isClosing;

    private CloseTabPage(TabSnapshot tab)
    {
        InitializeComponent();
        var culture = CultureInfo.GetCultureInfo("pt-BR");
        var paid = tab.Participants.Sum(person => person.SettledAmount);
        EstablishmentLabel.Text = tab.EstablishmentName;
        TotalLabel.Text = tab.Total.ToString("C", culture);
        PaidLabel.Text = paid.ToString("C", culture);
        BalanceLabel.Text = Math.Max(0m, tab.Total - paid).ToString("C", culture);
    }

    internal static async Task<bool> ShowAsync(INavigation navigation, TabSnapshot tab)
    {
        var page = new CloseTabPage(tab);
        await navigation.PushModalAsync(page);
        return await page._completion.Task;
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CloseAsync(false);
        return true;
    }

    private async void OnCancelClicked(object? sender, EventArgs e) => await CloseAsync(false);
    private async void OnConfirmClicked(object? sender, EventArgs e) => await CloseAsync(true);

    private async Task CloseAsync(bool confirmed)
    {
        if (_isClosing) return;
        _isClosing = true;
        await Navigation.PopModalAsync();
        _completion.TrySetResult(confirmed);
    }
}
