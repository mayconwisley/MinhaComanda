using System.Globalization;
using Microsoft.Maui.Accessibility;
using MinhaComanda.Modules.Tab.Application;

namespace MinhaComanda;

internal sealed record ItemEntryData(string Description, decimal UnitPrice, int Quantity);

public partial class ItemEntryPage : ContentPage
{
    private readonly TaskCompletionSource<ItemEntryData?> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _isClosing;

    public ItemEntryPage()
    {
        InitializeComponent();
    }

    internal static async Task<ItemEntryData?> ShowAsync(INavigation navigation)
    {
        var page = new ItemEntryPage();
        await navigation.PushModalAsync(page);
        return await page._completion.Task;
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CloseAsync(null);
        return true;
    }

    private void OnDescriptionCompleted(object? sender, EventArgs e) => PriceEntry.Focus();
    private void OnPriceFocused(object? sender, FocusEventArgs e)
    {
        if (MoneyInputParser.IsZeroPlaceholder(PriceEntry.Text))
            PriceEntry.Text = string.Empty;
    }

    private void OnPriceCompleted(object? sender, EventArgs e) => QuantityEntry.Focus();
    private void OnQuantityCompleted(object? sender, EventArgs e) => QuantityEntry.Unfocus();
    private async void OnBackClicked(object? sender, EventArgs e) => await CloseAsync(null);
    private async void OnCancelClicked(object? sender, EventArgs e) => await CloseAsync(null);

    private async void OnContinueClicked(object? sender, EventArgs e)
    {
        var description = DescriptionEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(description))
        {
            ShowValidation("Informe a descrição do item.", DescriptionEntry);
            return;
        }

        if (!MoneyInputParser.TryParse(PriceEntry.Text, out var unitPrice) || unitPrice < 0)
        {
            ShowValidation("Informe um preço igual ou maior que zero.", PriceEntry);
            return;
        }

        if (!int.TryParse(QuantityEntry.Text, NumberStyles.None, CultureInfo.InvariantCulture, out var quantity) || quantity <= 0)
        {
            ShowValidation("Informe uma quantidade maior que zero.", QuantityEntry);
            return;
        }

        await CloseAsync(new ItemEntryData(description, unitPrice, quantity));
    }

    private void ShowValidation(string message, Entry entry)
    {
        ValidationMessage.Text = message;
        ValidationMessage.IsVisible = true;
        SemanticScreenReader.Default.Announce(message);
        entry.Focus();
    }

    private async Task CloseAsync(ItemEntryData? value)
    {
        if (_isClosing) return;
        _isClosing = true;
        await Navigation.PopModalAsync();
        _completion.TrySetResult(value);
    }
}
