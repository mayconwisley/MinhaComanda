using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Maui.Accessibility;
using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda;

public partial class ParticipantPickerPage : ContentPage
{
    private readonly TaskCompletionSource<IReadOnlyCollection<Guid>?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly IReadOnlyCollection<ParticipantSnapshot> _participants;
    private readonly ObservableCollection<ParticipantSelectionItem> _participantItems = [];
    private readonly HashSet<Guid> _selectedIds;
    private bool _isClosing;

    public ICommand ToggleParticipantCommand { get; }

    private ParticipantPickerPage(string title, IReadOnlyCollection<ParticipantSnapshot> participants, IReadOnlyCollection<Guid>? selectedIds)
    {
        InitializeComponent();
        PageTitle.Text = title;
        _participants = participants;
        _selectedIds = selectedIds?.ToHashSet() ?? participants.Select(person => person.Id).ToHashSet();
        ToggleParticipantCommand = new Command<ParticipantSelectionItem>(ToggleParticipant);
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

    private void OnParticipantCheckedChanged(object? sender, CheckedChangedEventArgs e)
    {
        if (sender is not CheckBox { BindingContext: ParticipantSelectionItem item }) return;
        if (e.Value) _selectedIds.Add(item.Id);
        else _selectedIds.Remove(item.Id);
        ValidationMessage.IsVisible = false;
        UpdateSelectionSummary();
    }

    private async void OnConfirmClicked(object? sender, EventArgs e)
    {
        if (_selectedIds.Count == 0)
        {
            ValidationMessage.Text = "Selecione pelo menos uma pessoa para continuar.";
            ValidationMessage.IsVisible = true;
            SemanticScreenReader.Default.Announce(ValidationMessage.Text);
            return;
        }

        await CloseAsync(_selectedIds.ToArray());
    }

    private void RefreshRows()
    {
        _participantItems.Clear();
        UpdateSelectionSummary();

        foreach (var participant in _participants)
            _participantItems.Add(new ParticipantSelectionItem(participant, _selectedIds.Contains(participant.Id)));
    }

    private void ToggleParticipant(ParticipantSelectionItem? item)
    {
        if (item is null) return;

        SetParticipantSelection(item, !item.IsSelected);
    }

    private void SetParticipantSelection(ParticipantSelectionItem item, bool isSelected)
    {
        if (item.IsSelected == isSelected) return;

        if (isSelected) _selectedIds.Add(item.Id);
        else _selectedIds.Remove(item.Id);
        item.IsSelected = isSelected;
        ValidationMessage.IsVisible = false;
        UpdateSelectionSummary();
    }

    private void UpdateSelectionSummary()
    {
        var summary = $"{_selectedIds.Count} de {_participants.Count} pessoas selecionadas";
        SelectionSummary.Text = summary;
        SemanticProperties.SetDescription(SelectionSummary, summary);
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
        }
    }

    public Color CardBackground => IsSelected
        ? ThemeColor("#EEF2FF", "#252B49")
        : ThemeColor("#FFFFFF", "#151C2E");
    public Color CardStroke => IsSelected
        ? ThemeColor("#C7D2FE", "#4B5680")
        : ThemeColor("#E2E8F0", "#263149");
    private Color ThemeColor(string light, string dark) =>
        Color.FromArgb(_isDarkTheme ? dark : light);

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
