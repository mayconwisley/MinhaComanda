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
    private readonly Label _grossTotalLabel = new() { FontSize = VisualScale.Small };
    private readonly Label _itemCountLabel = new() { FontSize = VisualScale.Small };
    private readonly Label _paidTotalLabel = new() { FontSize = VisualScale.Small };
    private readonly Label _remainingTotalLabel = new() { FontSize = VisualScale.Metric, FontAttributes = FontAttributes.Bold };
    private readonly Label _headerStatus = new() { FontSize = VisualScale.Small };
    private readonly Label _visitStatus = new() { FontSize = VisualScale.Small };
    private readonly Dictionary<Guid, Label> _participantTimeLabels = new();
    private Microsoft.Maui.Dispatching.IDispatcherTimer? _visitTimer;
    private readonly HorizontalStackLayout _actions = new() { Spacing = 8 };
    private readonly Button _addPerson = new() { Text = "+ Pessoa", CornerRadius = 10, Padding = new Thickness(11, 6), FontSize = VisualScale.Caption };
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

    protected override void OnAppearing()
    {
        base.OnAppearing();
        UpdateVisitTimes();
        if (_tab.IsClosed) return;
        if (_visitTimer is null)
        {
            _visitTimer = Dispatcher.CreateTimer();
            _visitTimer.Interval = TimeSpan.FromMinutes(1);
            _visitTimer.Tick += (_, _) => UpdateVisitTimes();
        }
        _visitTimer.Start();
    }

    protected override void OnDisappearing()
    {
        _visitTimer?.Stop();
        base.OnDisappearing();
    }

    private void UpdateVisitTimes()
    {
        var now = DateTimeOffset.Now;
        var duration = VisitTimeText.Duration(VisitDurations.ForTab(_tab, now));
        _visitStatus.Text = $"Chegada: {VisitTimeText.Timestamp(_tab.ArrivedAt)} · Permanência: {duration}"
            + (_tab.ClosedAt is { } closed ? $"\nSaída: {VisitTimeText.Timestamp(closed)}" : string.Empty);
        foreach (var person in _tab.Participants)
        {
            if (!_participantTimeLabels.TryGetValue(person.Id, out var label)) continue;
            var stay = VisitTimeText.Duration(VisitDurations.ForParticipant(person, now, _tab.ClosedAt));
            var departure = person.DepartedAt is { } left ? $" · Saída: {VisitTimeText.Timestamp(left)}" : string.Empty;
            label.Text = $"Chegada: {VisitTimeText.Timestamp(person.ArrivedAt)}{departure}\nPermanência: {stay}";
        }
    }

    private void Build()
    {
        var titleBlock = new VerticalStackLayout { Spacing = 4 };
        var establishmentTitle = new Label { Text = _tab.EstablishmentName, FontSize = VisualScale.Section, FontAttributes = FontAttributes.Bold };
        SemanticProperties.SetHeadingLevel(establishmentTitle, SemanticHeadingLevel.Level1);
        titleBlock.Children.Add(establishmentTitle);
        _headerStatus.TextColor = MutedColor;
        titleBlock.Children.Add(_headerStatus);
        _visitStatus.TextColor = MutedColor;
        titleBlock.Children.Add(_visitStatus);
        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Auto), new ColumnDefinition(GridLength.Star) }, ColumnSpacing = 12 };
        header.Add(titleBlock, 1, 0);
        var backButton = new Button { Text = "←", FontSize = VisualScale.Display, WidthRequest = 56, HeightRequest = 56, BackgroundColor = Colors.Transparent, TextColor = ForegroundColor, Padding = 0, VerticalOptions = LayoutOptions.Center };
        SemanticProperties.SetDescription(backButton, "Voltar ao painel");
        backButton.Clicked += async (_, _) => await Navigation.PopModalAsync();
        header.Add(backButton, 0, 0);

        _actions.Children.Add(ActionButton("+ Item", async () => await _addItem(_tab)));
        _actions.Children.Add(ActionButton("Fechar", async () => await _closeTab(_tab)));

        var content = new VerticalStackLayout { Padding = new Thickness(24, 24, 24, 32), Spacing = 24 };
        content.Children.Add(header);
        content.Children.Add(_actions);
        var totals = new VerticalStackLayout { Spacing = 8, Padding = new Thickness(24) };
        totals.Children.Add(new Label { Text = "SALDO RESTANTE", FontSize = VisualScale.Caption, CharacterSpacing = 1, FontAttributes = FontAttributes.Bold, TextColor = AccentColor });
        _remainingTotalLabel.TextColor = ForegroundColor;
        totals.Children.Add(_remainingTotalLabel);
        totals.Children.Add(new BoxView { HeightRequest = 1, Color = MutedColor, Opacity = 0.3, Margin = new Thickness(0, 8) });
        totals.Children.Add(AmountRow("Total de unidades", _itemCountLabel));
        totals.Children.Add(AmountRow("Total da comanda", _grossTotalLabel));
        totals.Children.Add(AmountRow("Valor quitado", _paidTotalLabel));
        var totalsCard = new Border
        {
            BackgroundColor = SecondaryActionColor,
            Stroke = AccentColor.WithAlpha(0.25f),
            StrokeThickness = 1,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 24 },
            Content = totals
        };
        content.Children.Add(totalsCard);
        var itemsHeading = new Label { Text = "Itens da comanda", FontSize = VisualScale.Section, FontAttributes = FontAttributes.Bold, TextColor = ForegroundColor };
        SemanticProperties.SetHeadingLevel(itemsHeading, SemanticHeadingLevel.Level2);
        content.Children.Add(itemsHeading);
        content.Children.Add(_items);
        content.Children.Add(new BoxView { HeightRequest = 1, Color = Color.FromArgb("#858C87"), Opacity = 0.3, Margin = new Thickness(0, 4) });
        var peopleHeader = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        var peopleHeading = new Label { Text = "PESSOAS NA MESA", FontSize = VisualScale.Caption, CharacterSpacing = 1, FontAttributes = FontAttributes.Bold, TextColor = AccentColor, VerticalOptions = LayoutOptions.Center };
        SemanticProperties.SetHeadingLevel(peopleHeading, SemanticHeadingLevel.Level2);
        peopleHeader.Add(peopleHeading, 0, 0);
        _addPerson.Clicked += async (_, _) =>
        {
            await _addParticipant(_tab);
            await ReloadAsync();
        };
        peopleHeader.Add(_addPerson, 1, 0);
        content.Children.Add(peopleHeader);
        content.Children.Add(_people);
        var deleteButton = new Button
        {
            Text = "Excluir comanda",
            BackgroundColor = SecondaryActionColor,
            TextColor = AccentColor,
            CornerRadius = 14,
            Margin = new Thickness(0, 12, 0, 0)
        };
        SemanticProperties.SetDescription(deleteButton, "Excluir permanentemente esta comanda.");
        deleteButton.Clicked += async (_, _) => await DeleteTabAsync(deleteButton);
        content.Children.Add(deleteButton);

        Content = new ScrollView { Content = content };
        RefreshItems();
    }

    private Grid AmountRow(string title, Label amount)
    {
        var row = new Grid
        {
            ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
            ColumnSpacing = 8
        };
        row.Add(new Label { Text = title, TextColor = MutedColor, VerticalTextAlignment = TextAlignment.Center }, 0, 0);
        amount.TextColor = ForegroundColor;
        amount.HorizontalTextAlignment = TextAlignment.End;
        amount.VerticalTextAlignment = TextAlignment.Center;
        row.Add(amount, 1, 0);
        return row;
    }

    private async Task DeleteTabAsync(Button button)
    {
        if (button.IsEnabled == false) return;
        button.IsEnabled = false;
        try
        {
            var confirmed = await MessagePage.ConfirmAsync(Navigation, "Excluir comanda",
                $"Excluir permanentemente a comanda de {_tab.EstablishmentName}, incluindo itens e participantes? Esta ação não pode ser desfeita.",
                "Excluir comanda", "Cancelar", isDestructive: true);
            if (!confirmed) return;

            await _service.DeleteAsync(_tabId);
            await Navigation.PopModalAsync();
            await _refreshDashboard();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            await MessagePage.ShowAsync(Navigation, "Não foi possível excluir", "Não foi possível atualizar o armazenamento local. Tente novamente.");
        }
        finally { button.IsEnabled = true; }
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

    private Button ItemActionButton(string text, string description)
    {
        var button = new Button
        {
            Text = text,
            FontSize = VisualScale.Caption,
            Padding = new Thickness(5, 7),
            MinimumWidthRequest = 0,
            CornerRadius = 12,
            BackgroundColor = SecondaryActionColor,
            TextColor = AccentColor
        };
        SemanticProperties.SetDescription(button, description);
        return button;
    }

    private void RefreshItems()
    {
        _headerStatus.Text = _tab.IsClosed
            ? "Comanda encerrada · Somente leitura"
            : $"{_tab.Participants.Count(person => person.IsActive)} pessoas ativas · Em andamento";
        _actions.IsVisible = !_tab.IsClosed;
        _addPerson.IsVisible = !_tab.IsClosed;
        var paidTotal = _tab.IsClosed ? _tab.Total : _tab.Participants.Sum(person => person.SettledAmount);
        var remainingTotal = _tab.IsClosed ? 0m : Math.Max(0m, _tab.Total - paidTotal);
        var culture = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
        _grossTotalLabel.Text = _tab.Total.ToString("C", culture);
        _itemCountLabel.Text = _tab.Items.Sum(item => (long)item.Quantity).ToString("N0", culture);
        _paidTotalLabel.Text = paidTotal.ToString("C", culture);
        _remainingTotalLabel.Text = remainingTotal.ToString("C", culture);
        _items.Children.Clear();
        _people.Children.Clear();
        _participantTimeLabels.Clear();
        var participantTotals = TabCalculations.CalculateParticipantTotals(_tab);
        foreach (var person in _tab.Participants)
        {
            var consumed = participantTotals[person.Id];
            var balance = _tab.IsClosed ? 0m : consumed - person.SettledAmount;
            var personContent = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto) },
                ColumnSpacing = 8
            };
            personContent.Add(new Label
            {
                Text = person.Name + (person.IsActive ? string.Empty : " · saiu"),
                FontSize = VisualScale.Body,
                FontAttributes = FontAttributes.Bold,
                TextColor = ForegroundColor
            }, 0, 0);
            personContent.Add(new Label
            {
                Text = $"Consumo: {consumed.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))} · Falta quitar: {balance.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))}",
                FontSize = VisualScale.Caption,
                TextColor = MutedColor
            }, 0, 1);
            var timeLabel = new Label { FontSize = VisualScale.Caption, TextColor = MutedColor };
            _participantTimeLabels[person.Id] = timeLabel;
            personContent.Add(timeLabel, 0, 2);

            if (!_tab.IsClosed && person.IsActive)
            {
                var settleButton = new Button { Text = "Quitar e sair", FontSize = VisualScale.Caption, Padding = new Thickness(10, 6), CornerRadius = 9, VerticalOptions = LayoutOptions.Center };
                SemanticProperties.SetDescription(settleButton, $"Registrar quitação de {person.Name}");
                SemanticProperties.SetHint(settleButton, $"Confirma o pagamento de {balance.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"))} e encerra a participação desta pessoa.");
                settleButton.Clicked += async (_, _) => await SettleParticipantAsync(person, balance);
                personContent.Add(settleButton, 1, 0);
                Grid.SetRowSpan(settleButton, 3);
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

        UpdateVisitTimes();

        if (_tab.Items.Count == 0)
        {
            _items.Children.Add(new Label { Text = "Nenhum item lançado ainda.", TextColor = MutedColor });
            return;
        }

        var itemGroups = TabItemGroups.Create(_tab.Items);

        foreach (var group in itemGroups)
        {
            var batches = group.Batches;
            var item = batches[^1];
            var totalQuantity = group.Quantity;
            var participationGroups = ItemParticipationGroups.Create(batches);
            var participantSummary = string.Join(" · ", participationGroups.Select(participation =>
            {
                var count = participation.ParticipantIds.Count;
                return $"{participation.Quantity} un. para {count} {(count == 1 ? "pessoa" : "pessoas")}";
            }));

            var itemContent = new VerticalStackLayout { Spacing = 12 };
            var itemHeader = new Grid
            {
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                ColumnSpacing = 10
            };
            itemHeader.Add(new Label
            {
                Text = item.Description,
                FontAttributes = FontAttributes.Bold,
                FontSize = VisualScale.BodyLarge,
                TextColor = ForegroundColor,
                VerticalTextAlignment = TextAlignment.Center
            }, 0, 0);
            itemHeader.Add(new Label
            {
                Text = group.Total.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR")),
                FontAttributes = FontAttributes.Bold,
                FontSize = VisualScale.BodyLarge,
                TextColor = AccentColor,
                HorizontalTextAlignment = TextAlignment.End,
                VerticalTextAlignment = TextAlignment.Center
            }, 1, 0);
            itemContent.Children.Add(itemHeader);
            itemContent.Children.Add(new Label
            {
                Text = group.HasMultiplePrices
                    ? $"Quantidade: {totalQuantity} · Preços: {string.Join(" / ", batches.Select(batch => batch.UnitPrice).Distinct().Select(price => price.ToString("C", culture)))}"
                    : _tab.IsClosed
                    ? $"Quantidade: {totalQuantity} · {item.UnitPrice.ToString("C", culture)} por unidade"
                    : $"{item.UnitPrice.ToString("C", culture)} por unidade · {participantSummary}",
                FontSize = VisualScale.Caption,
                LineBreakMode = LineBreakMode.WordWrap,
                TextColor = MutedColor
            });

            var quantityControl = new HorizontalStackLayout
            {
                Spacing = 4,
                HorizontalOptions = LayoutOptions.Start,
                VerticalOptions = LayoutOptions.Center
            };
            if (!_tab.IsClosed)
            {
                var minus = new Button
                {
                    Text = "−",
                    WidthRequest = 40,
                    HeightRequest = 40,
                    Padding = 0,
                    CornerRadius = 12,
                    BackgroundColor = SecondaryActionColor,
                    TextColor = AccentColor,
                    IsEnabled = totalQuantity > 0
                };
                SemanticProperties.SetDescription(minus, $"Diminuir a quantidade de {item.Description}");
                SemanticProperties.SetHint(minus, $"Quantidade atual: {totalQuantity}.");
                minus.Clicked += async (_, _) => await RemoveLatestUnitAsync(batches);
                quantityControl.Children.Add(minus);
            }

            var quantity = new Label
            {
                Text = totalQuantity.ToString(),
                MinimumWidthRequest = 36,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                FontAttributes = FontAttributes.Bold,
                FontSize = VisualScale.Body,
                TextColor = ForegroundColor
            };
            SemanticProperties.SetDescription(quantity, $"Quantidade de {item.Description}: {totalQuantity}");
            quantityControl.Children.Add(quantity);

            if (!_tab.IsClosed)
            {
                var plus = new Button
                {
                    Text = "+",
                    WidthRequest = 40,
                    HeightRequest = 40,
                    Padding = 0,
                    CornerRadius = 12,
                    BackgroundColor = SecondaryActionColor,
                    TextColor = AccentColor
                };
                SemanticProperties.SetDescription(plus, $"Aumentar a quantidade de {item.Description}");
                SemanticProperties.SetHint(plus, "A nova unidade usa o preço do último lançamento e será dividida entre as pessoas ativas.");
                plus.Clicked += async (_, _) => await AddUnitForCurrentGroupAsync(group);
                quantityControl.Children.Add(plus);
            }
            if (_tab.IsClosed)
                AddReadOnlyParticipation(itemContent, participationGroups);
            else
                itemContent.Children.Add(quantityControl);

            if (!_tab.IsClosed)
            {
                var actions = new Grid
                {
                    ColumnDefinitions =
                    {
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Star),
                        new ColumnDefinition(GridLength.Star)
                    },
                    ColumnSpacing = 6
                };
                var editDescriptionButton = ItemActionButton("Editar nome", $"Editar o nome do item {item.Description}");
                editDescriptionButton.Clicked += async (_, _) => await EditItemDescriptionAsync(batches);
                actions.Add(editDescriptionButton, 0, 0);

                var editPriceButton = ItemActionButton("Editar preço", $"Editar o preço unitário de {item.Description}");
                editPriceButton.Clicked += async (_, _) => await EditUnitPriceAsync(group);
                actions.Add(editPriceButton, 1, 0);

                var addForGroup = ItemActionButton("＋ Unidade", $"Adicionar unidade de {item.Description} para pessoas selecionadas");
                SemanticProperties.SetHint(addForGroup, "Abre a seleção das pessoas que dividirão esta unidade.");
                addForGroup.Clicked += async (_, _) => await AddUnitForSelectedPeopleAsync(group);
                actions.Add(addForGroup, 2, 0);
                itemContent.Children.Add(actions);
            }

            var card = new Border
            {
                Padding = new Thickness(16),
                Stroke = Application.Current?.RequestedTheme == AppTheme.Dark
                    ? Color.FromArgb("#28334A")
                    : Color.FromArgb("#E2E8F0"),
                StrokeThickness = 1,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 20 },
                BackgroundColor = CardColor,
                Content = itemContent
            };
            _items.Children.Add(card);
        }
    }

    private void AddReadOnlyParticipation(VerticalStackLayout content, IReadOnlyList<ItemParticipationGroup> groups)
    {
        var details = new VerticalStackLayout { Spacing = 8, IsVisible = false };
        var names = _tab.Participants.ToDictionary(person => person.Id, person => person.Name);
        foreach (var group in groups)
        {
            var participants = group.ParticipantIds.Select(id => names.GetValueOrDefault(id) ?? "Participante indisponível");
            var detail = new VerticalStackLayout { Spacing = 3 };
            detail.Children.Add(new Label
            {
                Text = $"{group.Quantity} {(group.Quantity == 1 ? "unidade" : "unidades")}",
                FontAttributes = FontAttributes.Bold,
                FontSize = VisualScale.Small,
                TextColor = ForegroundColor
            });
            detail.Children.Add(new Label
            {
                Text = string.Join(", ", participants),
                FontSize = VisualScale.Small,
                TextColor = MutedColor,
                LineBreakMode = LineBreakMode.WordWrap
            });
            details.Children.Add(new Border
            {
                Padding = 12,
                StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                BackgroundColor = SecondaryActionColor,
                Content = detail
            });
        }

        var toggle = new Button
        {
            Text = "Ver divisão",
            BackgroundColor = Colors.Transparent,
            TextColor = AccentColor,
            Padding = new Thickness(0, 8),
            HorizontalOptions = LayoutOptions.Start,
            MinimumWidthRequest = 0
        };
        toggle.Clicked += (_, _) =>
        {
            details.IsVisible = !details.IsVisible;
            toggle.Text = details.IsVisible ? "Ocultar divisão" : "Ver divisão";
        };
        content.Children.Add(toggle);
        content.Children.Add(details);
    }

    private async Task RemoveLatestUnitAsync(IReadOnlyCollection<OrderItemSnapshot> batches)
    {
        var latest = batches.Last();
        if (batches.Sum(batch => batch.Quantity) == 1 &&
            !await MessagePage.ConfirmAsync(Navigation, "Remover item", $"Remover {latest.Description} da comanda?", "Remover", "Manter", isDestructive: true))
            return;

        await _service.UpdateItemQuantityAsync(_tabId, latest.Id, latest.Quantity - 1);
        await ReloadAsync();
        await _refreshDashboard();
    }

    private async Task SettleParticipantAsync(ParticipantSnapshot person, decimal balance)
    {
        var amount = balance.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
        var confirm = await MessagePage.ConfirmAsync(Navigation, "Quitar participação", $"Registrar que {person.Name} quitou {amount} e saiu da mesa? Os demais continuam com a comanda aberta.", "Quitar e sair");
        if (!confirm) return;

        await _service.SettleAndRemoveParticipantAsync(_tabId, person.Id, DateTimeOffset.Now);
        await ReloadAsync();
        await _refreshDashboard();
    }

    private async Task<bool> ConfirmUnitPriceAsync(TabItemGroup group)
    {
        if (!group.HasMultiplePrices) return true;
        var item = group.Batches[^1];
        var price = item.UnitPrice.ToString("C", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
        return await MessagePage.ConfirmAsync(Navigation, "Adicionar unidade",
            $"Este item tem preços diferentes. Adicionar uma unidade de {item.Description} pelo último preço, {price}?", "Adicionar");
    }

    private async Task AddUnitForSelectedPeopleAsync(TabItemGroup group)
    {
        if (!await ConfirmUnitPriceAsync(group)) return;
        var item = group.Batches[^1];
        var activeParticipants = _tab.Participants.Where(person => person.IsActive).ToArray();
        var selectedIds = await ParticipantPickerPage.ShowAsync(Navigation,
            $"Quem divide a próxima unidade de {item.Description}?", activeParticipants);
        if (selectedIds is null) return;

        await _service.AddItemAsync(_tabId, item.Description, item.UnitPrice, 1, selectedIds);
        await ReloadAsync();
        await _refreshDashboard();
    }

    private async Task AddUnitForCurrentGroupAsync(TabItemGroup group)
    {
        if (!await ConfirmUnitPriceAsync(group)) return;
        var item = group.Batches[^1];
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

    private async Task EditUnitPriceAsync(TabItemGroup group)
    {
        var item = group.Batches[0];
        var initialPrice = group.HasMultiplePrices ? null
            : item.UnitPrice.ToString("0.00", System.Globalization.CultureInfo.GetCultureInfo("pt-BR"));
        var input = await EntryPromptPage.ShowAsync(Navigation, "Editar preço",
            $"O novo preço unitário será aplicado às {group.Quantity} unidades de {item.Description}.", "Salvar",
            "0,00", initialPrice, Keyboard.Numeric);
        if (string.IsNullOrWhiteSpace(input)) return;
        if (!MoneyInputParser.TryParse(input, out var price) || price < 0)
        {
            await MessagePage.ShowAsync(Navigation, "Preço inválido", "Informe um valor igual ou maior que zero.");
            return;
        }

        try
        {
            await _service.UpdateItemPricesAsync(_tabId, group.Batches.Select(batch => batch.Id).ToArray(), price);
        }
        catch (InvalidOperationException exception)
        {
            await MessagePage.ShowAsync(Navigation, "Não foi possível alterar o preço", exception.Message);
            return;
        }
        _tab = await GetTabAsync();
        RefreshItems();
        await _refreshDashboard();
    }

    private async Task EditItemDescriptionAsync(IReadOnlyCollection<OrderItemSnapshot> items)
    {
        var item = items.First();
        var input = await EntryPromptPage.ShowAsync(Navigation, "Editar nome do item",
            "Atualize a descrição do item.", "Salvar", "Ex.: Cerveja", item.Description);
        if (input is null) return;
        if (string.IsNullOrWhiteSpace(input))
        {
            await MessagePage.ShowAsync(Navigation, "Nome inválido", "Informe o nome do item.");
            return;
        }

        await _service.UpdateItemDescriptionAsync(_tabId, items.Select(existing => existing.Id).ToArray(), input);
        await ReloadAsync();
        await _refreshDashboard();
    }

    private Color ForegroundColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#F1F5F9") : Color.FromArgb("#172033");
    private Color MutedColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#9AA8BF") : Color.FromArgb("#64748B");
    private Color CardColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#151C2E") : Colors.White;
    private Color AccentColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#A5B4FC") : Color.FromArgb("#4F46E5");
    private Color SecondaryActionColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#252B49") : Color.FromArgb("#EEF2FF");
    private Color BackgroundColorForTheme => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#0B1020") : Color.FromArgb("#F5F7FB");

}
