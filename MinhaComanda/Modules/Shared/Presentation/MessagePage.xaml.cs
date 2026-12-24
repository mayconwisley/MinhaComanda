namespace MinhaComanda;

public partial class MessagePage : ContentPage
{
    private readonly MessageCompletion _completion = new();

    private MessagePage(string title, string message, string confirm, string? cancel, bool isDestructive)
    {
        InitializeComponent();
        PageTitle.Text = title;
        MessageLabel.Text = message;
        ConfirmButton.Text = confirm;
        CancelButton.IsVisible = cancel is not null;
        CancelButton.Text = cancel;
        NoticeLabel.IsVisible = isDestructive;
        if (cancel is null) Grid.SetColumnSpan(ConfirmButton, 2);
        if (cancel is null) Grid.SetColumn(ConfirmButton, 0);
    }

    public static async Task<bool> ConfirmAsync(INavigation navigation, string title, string message,
        string confirm, string cancel = "Cancelar", bool isDestructive = false)
    {
        var page = new MessagePage(title, message, confirm, cancel, isDestructive);
        await navigation.PushModalAsync(page);
        return await page._completion.Result;
    }

    public static async Task ShowAsync(INavigation navigation, string title, string message, string confirm = "Entendi")
    {
        var page = new MessagePage(title, message, confirm, null, false);
        await navigation.PushModalAsync(page);
        await page._completion.Result;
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
        if (!_completion.TryBeginClose()) return;
        try
        {
            await Navigation.PopModalAsync();
            _completion.Complete(confirmed);
        }
        catch
        {
            _completion.ResetClose();
            throw;
        }
    }
}
