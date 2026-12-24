namespace MinhaComanda;

public partial class EntryPromptPage : ContentPage
{
    private readonly TaskCompletionSource<string?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private bool _isClosing;

    private EntryPromptPage(string title, string message, string placeholder, string accept, string? initialValue, Keyboard keyboard)
    {
        InitializeComponent();
        Title = title;
        PageTitle.Text = title;
        PageMessage.Text = message;
        AcceptButton.Text = accept;
        InputEntry.Placeholder = placeholder;
        InputEntry.Text = initialValue;
        InputEntry.Keyboard = keyboard;
        SemanticProperties.SetDescription(InputEntry, title);
        SemanticProperties.SetHint(InputEntry, message);
    }

    public static async Task<string?> ShowAsync(INavigation navigation, string title, string message,
        string accept, string placeholder, string? initialValue = null, Keyboard? keyboard = null)
    {
        var page = new EntryPromptPage(title, message, placeholder, accept, initialValue, keyboard ?? Keyboard.Default);
        await navigation.PushModalAsync(page);
        return await page._completion.Task;
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CloseAsync(null);
        return true;
    }

    private async void OnBackClicked(object? sender, EventArgs e) => await CloseAsync(null);
    private async void OnCancelClicked(object? sender, EventArgs e) => await CloseAsync(null);
    private async void OnAcceptClicked(object? sender, EventArgs e) => await CloseAsync(InputEntry.Text ?? string.Empty);
    private async void OnEntryCompleted(object? sender, EventArgs e) => await CloseAsync(InputEntry.Text ?? string.Empty);

    private async Task CloseAsync(string? value)
    {
        if (_isClosing) return;
        _isClosing = true;
        await Navigation.PopModalAsync();
        _completion.TrySetResult(value);
    }
}
