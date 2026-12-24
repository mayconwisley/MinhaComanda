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
    private readonly Label _grossTotalLabel = new() { FontSize = 13 };
    private readonly Label _paidTotalLabel = new() { FontSize = 13 };
    private readonly Label _remainingTotalLabel = new() { FontSize = 20, FontAttributes = FontAttributes.Bold };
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
        BackgroundColor = BackgroundColorForTheme;
        Build();
    }

    private void Build()
    {
        var titleBlock = new VerticalStackLayout { Spacing = 4 };
        var establishmentTitle = new Label { Text = _tab.EstablishmentName, FontSize = 24, FontAttributes = FontAttributes.Bold };
        SemanticProperties.SetHeadingLevel(establishmentTitle, SemanticHeadingLevel.Level1);
        titleBlock.Children.Add(establishmentTitle);
        titleBlock.Children.Add(new Label { Text = $"{_tab.Participants.Count(person => person.IsActive)} pessoas ativas · {(_tab.IsClosed ? "Encerrada" : "Em andamento")}", FontSize = 13, TextColor = MutedColor });
        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, ColumnSpacing = 12 };
        header.Add(titleBlock, 0, 0);
        var backButton = new Button { Text = "←", FontSize = 38, WidthRequest = 56, HeightRequest = 56, BackgroundColor = Colors.Transparent, TextColor = ForegroundColor, Padding = 0, VerticalOptions = LayoutOptions.Center };
        SemanticProperties.SetDescription(backButton, "Voltar ao painel");
        backButton.Clicked += async (_, _) => await Navigation.PopModalAsync();
        header.Add(backButton, 1, 0);

        var actions = new HorizontalStackLayout { Spacing = 8 };
        if (!_tab.IsClosed)
        {
            actions.Children.Add(ActionButton("+ Item", async () => await _addItem(_tab)));
            actions.Children.Add(ActionButton("Fechar", async () => await _closeTab(_tab)));
        }

        var content = new VerticalStackLayout { Padding = new Thickness(20, 24, 20, 36), Spacing = 18 };
        content.Children.Add(header);
        content.Children.Add(actions);
        var itemsHeading = new Label { Text = "ITENS DA COMANDA", FontSize = 18, FontAttributes = FontAttributes.Bold };
        SemanticProperties.SetHeadingLevel(itemsHeading, SemanticHeadingLevel.Level2);
        content.Children.Add(itemsHeading);
        content.Children.Add(_items);
        var totals = new VerticalStackLayout { Spacing = 9, Padding = new Thickness(17), BackgroundColor = CardColor };
        totals.Children.Add(_grossTotalLabel);
        totals.Children.Add(_paidTotalLabel);
        totals.Children.Add(_remainingTotalLabel);
        var totalsCard = new Border { StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 }, Content = totals };
        content.Children.Add(totalsCard);
        content.Children.Add(new BoxView { HeightRequest = 1, Color = Color.FromArgb("#858C87"), Opacity = 0.3, Margin = new Thickness(0, 4) });
        var peopleHeader = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        var peopleHeading = new Label { Text = "PESSOAS NA MESA", FontSize = 12, CharacterSpacing = 1, FontAttributes = FontAttributes.Bold, TextColor = AccentColor, VerticalOptions = LayoutOptions.Center };
        SemanticProperties.SetHeadingLevel(peopleHeading, SemanticHeadingLevel.Level2);
        peopleHeader.Add(peopleHeading, 0, 0);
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
        SemanticProperties.SetDescription(button, text.TrimStart('+', ' '));
        SemanticProperties.SetHint(button, text.Contains("Fechar", StringComparison.OrdinalIgnoreCase)
            ? "Encerra esta comanda e registra os valores finais."
            : "Executa esta ação na comanda aberta.");
        button.Clicked += async (_, _) =>
        {
            await action();
            _tab = await GetTabAsync();
            RefreshItems();
            await _refreshDashboard();
        };
        return button;
    }

    private void RefreshItems()
    {
        var paidTotal = _tab.IsClosed ? _tab.Total : _tab.Participants.Sum(person => person.SettledAmount);
        var remainingTotal = _tab.IsClosed ? 0m : Math.Max(0m, _tab.Total - paidTotal);
        var culture = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
        _grossTotalLabel.Text = $"Total geral: {_tab.Total.ToString("C", culture)}";
        _paidTotalLabel.Text = $"Já pago: {paidTotal.ToString("C", culture)}";
        _remainingTotalLabel.Text = $"Restante a pagar: {remainingTotal.ToString("C", culture)}";
        _items.Children.Clear();
        _people.Children.Clear();
        var participantTotals = TabCalculations.CalculateParticipantTotals(_tab);
        foreach (var person in _tab.Participants)
        {
            var consumed = participantTotals[person.Id];
            var balance = _tab.IsClosed ? 0m : consumed - person.SettledAmount;
            var personContent = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) },
                ColumnSpacing = 8
            };
            personContent.Add(new Label
            {
                Text = person.Name + (person.IsActive ? string.Empty : " · saiu"),
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = ForegroundColor
            }, 0, 0);
            personContent.Add(new Label
            {
                Text = $"Consumo: {consumed.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))} · Falta quitar: {balance.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))}",
                FontSize = 12,
                TextColor = MutedColor
            }, 0, 1);

            if (!_tab.IsClosed && person.IsActive)
            {
                var settleButton = new Button { Text = "Quitar e sair", FontSize = 11, Padding = new Thickness(10, 6), CornerRadius = 9, VerticalOptions = LayoutOptions.Center };
                SemanticProperties.SetDescription(settleButton, $"Registrar quitação de {person.Name}");
                SemanticProperties.SetHint(settleButton, $"Confirma o pagamento de {balance.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))} e encerra a participação desta pessoa.");
                settleButton.Clicked += async (_, _) => await SettleParticipantAsync(person, balance);
                personContent.Add(settleButton, 1, 0);
                Grid.SetRowSpan(settleButton, 2);
            }

            _people.Children.Add(new Border
            {
                Padding = 13,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
                BackgroundColor = CardColor,
                Content = personContent
            });
        }

        if (_tab.Items.Count == 0)
        {
            _items.Children.Add(new Label { Text = "Nenhum item lançado ainda.", TextColor = MutedColor });
            return;
        }

        var itemGroups = _tab.Items
            .GroupBy(item => (Description: item.Description.Trim().ToUpperInvariant(), item.UnitPrice))
            .ToArray();

        foreach (var group in itemGroups)
        {
            var batches = group.ToArray();
            var item = batches[0];
            var totalQuantity = batches.Sum(batch => batch.Quantity);
            var participantSummary = string.Join(" + ", batches
                .GroupBy(batch => string.Join(",", batch.ParticipantIds.Order()))
                .Select(batchGroup => $"{batchGroup.Sum(batch => batch.Quantity)}×{batchGroup.First().ParticipantIds.Count}"));
            var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) }, RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) }, ColumnSpacing = 10 };
            row.Add(new Label { Text = item.Description, FontAttributes = FontAttributes.Bold, FontSize = 15 }, 0, 0);
            row.Add(new Label { Text = $"{item.UnitPrice.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))} cada · {participantSummary} pessoa(s)", FontSize = 12, TextColor = MutedColor }, 0, 1);

            var controls = new HorizontalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
            var minus = new Button { Text = "−", WidthRequest = 44, Padding = 0, CornerRadius = 10, IsEnabled = !_tab.IsClosed && totalQuantity > 0 };
            SemanticProperties.SetDescription(minus, $"Diminuir a quantidade de {item.Description}");
            SemanticProperties.SetHint(minus, $"Quantidade atual: {totalQuantity}.");
            var quantity = new Label { Text = totalQuantity.ToString(), WidthRequest = 28, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center, FontAttributes = FontAttributes.Bold };
            SemanticProperties.SetDescription(quantity, $"Quantidade de {item.Description}: {totalQuantity}");
            var plus = new Button { Text = "+", WidthRequest = 44, Padding = 0, CornerRadius = 10, IsEnabled = !_tab.IsClosed };
            SemanticProperties.SetDescription(plus, $"Aumentar a quantidade de {item.Description}");
            SemanticProperties.SetHint(plus, "A nova unidade será dividida entre as pessoas ativas.");
            minus.Clicked += async (_, _) => await RemoveLatestUnitAsync(batches);
            plus.Clicked += async (_, _) => await AddUnitForCurrentGroupAsync(item);
            controls.Children.Add(minus);
            controls.Children.Add(quantity);
            controls.Children.Add(plus);
            row.Add(controls, 1, 0);
            row.Add(new Label { Text = (item.UnitPrice * totalQuantity).ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")), FontAttributes = FontAttributes.Bold, TextColor = AccentColor, VerticalOptions = LayoutOptions.Center }, 1, 1);
            var card = new Border { Padding = 14, StrokeThickness = 0, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 17 }, BackgroundColor = CardColor, Content = row };
            if (!_tab.IsClosed)
            {
                var addForGroup = new Button
                {
                    Text = "+ Unidade para pessoas...",
                FontSize = 12,
                    Padding = new Thickness(10, 5),
                    CornerRadius = 8,
                    HorizontalOptions = LayoutOptions.Start,
                    Margin = new Thickness(0, 8, 0, 0)
                };
                SemanticProperties.SetDescription(addForGroup, $"Adicionar unidade de {item.Description} para pessoas selecionadas");
                SemanticProperties.SetHint(addForGroup, "Abre a seleção das pessoas que dividirão esta unidade.");
                addForGroup.Clicked += async (_, _) => await AddUnitForSelectedPeopleAsync(item);
                var itemContent = new VerticalStackLayout { Spacing = 0 };
                itemContent.Children.Add(row);
                var editPriceButton = new Button
                {
                    Text = "Editar preço",
                    FontSize = 12,
                    BackgroundColor = Colors.Transparent,
                    TextColor = AccentColor,
                    HorizontalOptions = LayoutOptions.Start,
                    Padding = new Thickness(10, 8)
                };
                SemanticProperties.SetDescription(editPriceButton, $"Editar o preço unitário de {item.Description}");
                editPriceButton.Clicked += async (_, _) => await EditUnitPriceAsync(item);
                itemContent.Children.Add(editPriceButton);
                itemContent.Children.Add(addForGroup);
                card.Content = itemContent;
            }
            _items.Children.Add(card);
        }
    }

    private async Task RemoveLatestUnitAsync(IReadOnlyCollection<OrderItemSnapshot> batches)
    {
        var latest = batches.Last();
        if (batches.Sum(batch => batch.Quantity) == 1 &&
            !await DisplayAlertAsync("Remover item", $"Remover {latest.Description} da comanda?", "Remover", "Manter"))
            return;

        await _service.UpdateItemQuantityAsync(_tabId, latest.Id, latest.Quantity - 1);
        await ReloadAsync();
        await _refreshDashboard();
    }

    private async Task SettleParticipantAsync(ParticipantSnapshot person, decimal balance)
    {
        var amount = balance.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
        var confirm = await DisplayAlertAsync("Quitar participação", $"Registrar que {person.Name} quitou {amount} e saiu da mesa? Os demais continuam com a comanda aberta.", "Quitar e remover", "Cancelar");
        if (!confirm) return;

        await _service.SettleAndRemoveParticipantAsync(_tabId, person.Id);
        await ReloadAsync();
        await _refreshDashboard();
    }

    private async Task AddUnitForSelectedPeopleAsync(OrderItemSnapshot item)
    {
        var activeParticipants = _tab.Participants.Where(person => person.IsActive).ToArray();
        var selectedIds = await ParticipantPickerPage.ShowAsync(Navigation,
            $"Quem divide a próxima unidade de {item.Description}?", activeParticipants);
        if (selectedIds is null) return;

        await _service.AddItemAsync(_tabId, item.Description, item.UnitPrice, 1, selectedIds);
        await ReloadAsync();
        await _refreshDashboard();
    }

    private async Task AddUnitForCurrentGroupAsync(OrderItemSnapshot item)
    {
        // A unidade nova usa as pessoas cadastradas agora; as unidades antigas mantêm seu grupo original.
        var participantIds = _tab.Participants.Where(person => person.IsActive).Select(person => person.Id).ToArray();
        await _service.AddItemAsync(_tabId, item.Description, item.UnitPrice, 1, participantIds);
        await ReloadAsync();
        await _refreshDashboard();
    }

    private async Task ReloadAsync()
    {
        _tab = await GetTabAsync();
        RefreshItems();
    }

    private async Task<TabSnapshot> GetTabAsync() =>
        await _service.GetByIdAsync(_tabId) ?? throw new InvalidOperationException("Comanda não encontrada.");

    private async Task EditUnitPriceAsync(OrderItemSnapshot item)
    {
        var input = await EntryPromptPage.ShowAsync(Navigation, "Editar preço", $"Preço unitário de {item.Description}.", "Salvar",
            "0,00", item.UnitPrice.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")), Keyboard.Numeric);
        if (string.IsNullOrWhiteSpace(input)) return;
        if (!MoneyInputParser.TryParse(input, out var price) || price < 0)
        {
            await DisplayAlertAsync("Preço inválido", "Informe um valor igual ou maior que zero.", "Entendi");
            return;
        }

        await _service.UpdateItemPriceAsync(_tabId, item.Id, price);
        _tab = await GetTabAsync();
        RefreshItems();
        await _refreshDashboard();
    }

    private Color ForegroundColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#F1F5F9") : Color.FromArgb("#172033");
    private Color MutedColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#9AA8BF") : Color.FromArgb("#64748B");
    private Color CardColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#151C2E") : Colors.White;
    private Color AccentColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#A5B4FC") : Color.FromArgb("#4F46E5");
    private Color BackgroundColorForTheme => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#0B1020") : Color.FromArgb("#F5F7FB");

}
