using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda;

internal partial class ParticipantPickerPage : ContentPage
{
    private readonly TaskCompletionSource<IReadOnlyCollection<Guid>?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly IReadOnlyCollection<ParticipantSnapshot> _participants;
    private readonly ObservableCollection<ParticipantSelectionItem> _participantItems = [];
    private readonly HashSet<Guid> _selectedIds;
    private bool _isClosing;

    private ParticipantPickerPage(string title, IReadOnlyCollection<ParticipantSnapshot> participants, IReadOnlyCollection<Guid>? selectedIds)
    {
        InitializeComponent();
        PageTitle.Text = title;
        _participants = participants;
        _selectedIds = selectedIds?.ToHashSet() ?? participants.Select(person => person.Id).ToHashSet();
        ParticipantList.ItemsSource = _participantItems;
        RefreshRows();
    }

    public static async Task<IReadOnlyCollection<Guid>?> ShowAsync(INavigation navigation, string title,
        IReadOnlyCollection<ParticipantSnapshot> participants, IReadOnlyCollection<Guid>? selectedIds = null)
    {
        var page = new ParticipantPickerPage(title, participants, selectedIds);
        await navigation.PushModalAsync(page);
        return await page._completion.Task;
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CloseAsync(null);
        return true;
    }

    private async void OnBackClicked(object? sender, EventArgs e) => await CloseAsync(null);

    private async void OnConfirmClicked(object? sender, EventArgs e)
    {
        if (_selectedIds.Count == 0)
        {
            ValidationMessage.Text = "Selecione pelo menos uma pessoa para continuar.";
            ValidationMessage.IsVisible = true;
            return;
        }

        await CloseAsync(_selectedIds.ToArray());
    }

    private void RefreshRows()
    {
        _participantItems.Clear();
        SelectionSummary.Text = $"{_selectedIds.Count} de {_participants.Count} selecionadas";

        foreach (var participant in _participants)
            _participantItems.Add(new ParticipantSelectionItem(participant, _selectedIds.Contains(participant.Id)));
    }

    private void OnParticipantTapped(object? sender, TappedEventArgs e)
    {
        if (sender is not TapGestureRecognizer { BindingContext: ParticipantSelectionItem item }) return;

        if (!_selectedIds.Add(item.Id)) _selectedIds.Remove(item.Id);
        ValidationMessage.IsVisible = false;
        RefreshRows();
    }

    private async Task CloseAsync(IReadOnlyCollection<Guid>? value)
    {
        if (_isClosing) return;
        _isClosing = true;
        await Navigation.PopModalAsync();
        _completion.TrySetResult(value);
    }

    private static Color ThemeColor(string light, string dark) =>
        Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb(dark) : Color.FromArgb(light);
}

internal sealed class ParticipantSelectionItem : INotifyPropertyChanged
{
    private bool _isSelected;
    private readonly bool _isDarkTheme;

    public ParticipantSelectionItem(ParticipantSnapshot participant, bool isSelected)
    {
        Id = participant.Id;
        Name = participant.Name;
        _isDarkTheme = Application.Current?.RequestedTheme == AppTheme.Dark;
        IsSelected = isSelected;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    public Guid Id { get; }
    public string Name { get; }

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (_isSelected == value) return;
            _isSelected = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CardBackground));
            OnPropertyChanged(nameof(CardStroke));
            OnPropertyChanged(nameof(IndicatorBackground));
            OnPropertyChanged(nameof(IndicatorStroke));
            OnPropertyChanged(nameof(IndicatorText));
        }
    }

    public Color CardBackground => IsSelected
        ? ThemeColor("#EEF2FF", "#252B49")
        : ThemeColor("#FFFFFF", "#151C2E");
    public Color CardStroke => IsSelected
        ? ThemeColor("#C7D2FE", "#4B5680")
        : ThemeColor("#E2E8F0", "#263149");
    public Color IndicatorBackground => IsSelected ? Color.FromArgb("#4F46E5") : Colors.Transparent;
    public Color IndicatorStroke => IsSelected
        ? Color.FromArgb("#4F46E5")
        : ThemeColor("#CBD5E1", "#475569");
    public string IndicatorText => IsSelected ? "✓" : string.Empty;

    private Color ThemeColor(string light, string dark) =>
        Color.FromArgb(_isDarkTheme ? dark : light);

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
