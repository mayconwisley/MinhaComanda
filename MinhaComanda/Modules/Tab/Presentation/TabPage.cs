using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda;

internal sealed class TabPage : ContentPage
{
    private readonly Guid _tabId;
    private readonly TabService _service;
    private readonly Func<Task> _refreshDashboard;
    private readonly Func<TabSnapshot, Task> _addItem;
    private readonly Func<TabSnapshot, Task> _addParticipant;
    private readonly Func<TabSnapshot, Task> _closeTab;
    private readonly VerticalStackLayout _items = new() { Spacing = 10 };
    private readonly VerticalStackLayout _people = new() { Spacing = 6 };
    private readonly Label _totalLabel = new() { FontSize = 20, FontAttributes = FontAttributes.Bold };
    private TabSnapshot _tab;

    public TabPage(TabSnapshot tab, TabService service, Func<Task> refreshDashboard,
        Func<TabSnapshot, Task> addItem, Func<TabSnapshot, Task> addParticipant, Func<TabSnapshot, Task> closeTab)
    {
        _tab = tab;
        _tabId = tab.Id;
        _service = service;
        _refreshDashboard = refreshDashboard;
        _addItem = addItem;
        _addParticipant = addParticipant;
        _closeTab = closeTab;
        Title = tab.EstablishmentName;
        BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#111512") : Color.FromArgb("#F4F6F4");
        Build();
    }

    private void Build()
    {
        var titleBlock = new VerticalStackLayout { Spacing = 4 };
        titleBlock.Children.Add(new Label { Text = _tab.EstablishmentName, FontSize = 24, FontAttributes = FontAttributes.Bold });
        titleBlock.Children.Add(new Label { Text = $"{_tab.Participants.Count} pessoas · {(_tab.IsClosed ? "Encerrada" : "Em andamento")}", FontSize = 13, TextColor = Color.FromArgb("#858C87") });
        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, ColumnSpacing = 12 };
        header.Add(titleBlock, 0, 0);
        var backButton = new Button { Text = "← Voltar", CornerRadius = 12, Padding = new Thickness(12, 8), VerticalOptions = LayoutOptions.Center };
        backButton.Clicked += async (_, _) => await Navigation.PopModalAsync();
        header.Add(backButton, 1, 0);

        var actions = new HorizontalStackLayout { Spacing = 8 };
        if (!_tab.IsClosed)
        {
            actions.Children.Add(ActionButton("+ Item", async () => await _addItem(_tab)));
            actions.Children.Add(ActionButton("Fechar", async () => await _closeTab(_tab)));
        }

        var content = new VerticalStackLayout { Padding = new Thickness(18, 20), Spacing = 16 };
        content.Children.Add(header);
        content.Children.Add(actions);
        content.Children.Add(new Label { Text = "ITENS DA COMANDA", FontSize = 18, FontAttributes = FontAttributes.Bold });
        content.Children.Add(_items);
        content.Children.Add(_totalLabel);
        content.Children.Add(new BoxView { HeightRequest = 1, Color = Color.FromArgb("#858C87"), Opacity = 0.3, Margin = new Thickness(0, 4) });
        var peopleHeader = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        peopleHeader.Add(new Label { Text = "PESSOAS NA MESA", FontSize = 12, CharacterSpacing = 1, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E8B68"), VerticalOptions = LayoutOptions.Center }, 0, 0);
        if (!_tab.IsClosed)
        {
            var addPerson = new Button { Text = "+ Pessoa", CornerRadius = 10, Padding = new Thickness(11, 6), FontSize = 12 };
            addPerson.Clicked += async (_, _) =>
            {
                await _addParticipant(_tab);
                await ReloadAsync();
            };
            peopleHeader.Add(addPerson, 1, 0);
        }
        content.Children.Add(peopleHeader);
        content.Children.Add(_people);

        Content = new ScrollView { Content = content };
        RefreshItems();
    }

    private Button ActionButton(string text, Func<Task> action)
    {
        var button = new Button { Text = text, CornerRadius = 12, Padding = new Thickness(14, 9) };
        button.Clicked += async (_, _) =>
        {
            await action();
            _tab = (await _service.GetAllAsync()).Single(item => item.Id == _tabId);
            RefreshItems();
            await _refreshDashboard();
        };
        return button;
    }

    private void RefreshItems()
    {
        _totalLabel.Text = $"Total: {_tab.Total.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))}";
        _items.Children.Clear();
        _people.Children.Clear();
        foreach (var person in _tab.Participants)
            _people.Children.Add(new Label { Text = $"• {person.Name}", FontSize = 14, TextColor = Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#F1F3F1") : Color.FromArgb("#202522") });

        if (_tab.Items.Count == 0)
        {
            _items.Children.Add(new Label { Text = "Nenhum item lançado ainda.", TextColor = Color.FromArgb("#858C87") });
            return;
        }

        foreach (var item in _tab.Items)
        {
            var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) }, ColumnSpacing = 10 };
            row.Add(new Label { Text = item.Description, FontAttributes = FontAttributes.Bold, FontSize = 15 }, 0, 0);
            row.Add(new Label { Text = $"{item.UnitPrice.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))} cada · {item.ParticipantIds.Count} pessoa(s)", FontSize = 11, TextColor = Color.FromArgb("#858C87") }, 0, 1);

            var controls = new HorizontalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
            var minus = new Button { Text = "−", WidthRequest = 42, Padding = 0, CornerRadius = 10, IsEnabled = !_tab.IsClosed && item.Quantity > 0 };
            var quantity = new Label { Text = item.Quantity.ToString(), WidthRequest = 28, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center, FontAttributes = FontAttributes.Bold };
            var plus = new Button { Text = "+", WidthRequest = 42, Padding = 0, CornerRadius = 10, IsEnabled = !_tab.IsClosed };
            minus.Clicked += async (_, _) => await ChangeQuantityAsync(item, item.Quantity - 1);
            plus.Clicked += async (_, _) => await ChangeQuantityAsync(item, item.Quantity + 1);
            controls.Children.Add(minus);
            controls.Children.Add(quantity);
            controls.Children.Add(plus);
            row.Add(controls, 1, 0);
            row.Add(new Label { Text = (item.UnitPrice * item.Quantity).ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")), FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E8B68"), VerticalOptions = LayoutOptions.Center }, 1, 1);
            var card = new Border { Padding = 12, StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 13 }, BackgroundColor = Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#191E1A") : Colors.White, Content = row };
            if (!_tab.IsClosed)
            {
                var editPrice = new TapGestureRecognizer();
                editPrice.Tapped += async (_, _) => await EditUnitPriceAsync(item);
                card.GestureRecognizers.Add(editPrice);
            }
            _items.Children.Add(card);
        }
    }

    private async Task ReloadAsync()
    {
        _tab = (await _service.GetAllAsync()).Single(item => item.Id == _tabId);
        RefreshItems();
    }

    private async Task EditUnitPriceAsync(OrderItemSnapshot item)
    {
        var input = await DisplayPromptAsync("Editar preço", $"Preço unitário de {item.Description}", "Salvar", "Cancelar",
            item.UnitPrice.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")), keyboard: Keyboard.Numeric);
        if (string.IsNullOrWhiteSpace(input)) return;
        if (!TryParsePrice(input, out var price) || price < 0)
        {
            await DisplayAlertAsync("Preço inválido", "Informe um valor igual ou maior que zero.", "Entendi");
            return;
        }

        await _service.UpdateItemPriceAsync(_tabId, item.Id, price);
        _tab = (await _service.GetAllAsync()).Single(tab => tab.Id == _tabId);
        RefreshItems();
        await _refreshDashboard();
    }

    private static bool TryParsePrice(string input, out decimal price)
    {
        var value = input.Trim().Replace("R$", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        var hasComma = value.Contains(',');
        var hasDot = value.Contains('.');

        if (hasComma && hasDot)
        {
            var decimalSeparator = value.LastIndexOf(',') > value.LastIndexOf('.') ? ',' : '.';
            var groupSeparator = decimalSeparator == ',' ? '.' : ',';
            value = value.Replace(groupSeparator.ToString(), string.Empty, StringComparison.Ordinal)
                .Replace(decimalSeparator, '.');
        }
        else
        {
            value = value.Replace(',', '.');
        }

        return decimal.TryParse(value, System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture, out price);
    }

    private async Task ChangeQuantityAsync(OrderItemSnapshot item, int quantity)
    {
        if (quantity == 0 && !await DisplayAlertAsync("Remover item", $"Remover {item.Description} da comanda?", "Remover", "Manter")) return;
        await _service.UpdateItemQuantityAsync(_tabId, item.Id, quantity);
        _tab = (await _service.GetAllAsync()).Single(tab => tab.Id == _tabId);
        RefreshItems();
        await _refreshDashboard();
    }
}
