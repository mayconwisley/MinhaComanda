using System.Globalization;
using System.Diagnostics;
using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda;

public partial class MainPage : ContentPage
{
    private readonly TabService _tabs;
    private AppTheme _selectedTheme = AppTheme.Unspecified;

    public MainPage(TabService tabs)
    {
        InitializeComponent();
        _tabs = tabs;
        ThemeButton.Text = Preferences.Default.Get("user-app-theme", "Auto");
        _selectedTheme = ThemeButton.Text switch
        {
            "Escuro" => AppTheme.Dark,
            "Claro" => AppTheme.Light,
            _ => AppTheme.Unspecified
        };
        Loaded += OnPageLoaded;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (Application.Current is { } application)
            application.UserAppTheme = _selectedTheme;
    }

    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        try
        {
            await RefreshAsync();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Falha ao carregar o dashboard: {exception}");
            await DisplayAlertAsync("Não foi possível carregar", exception.Message, "Fechar");
        }
    }

    private async Task RefreshAsync()
    {
        var allTabs = await _tabs.GetAllAsync();
        var dashboard = await _tabs.GetDashboardAsync();
        TotalSpentLabel.Text = FormatCurrency(dashboard.TotalSpent);
        TabCountLabel.Text = dashboard.TabCount.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        OpenCountLabel.Text = $"{dashboard.OpenTabCount} abertas";
        AverageLabel.Text = FormatCurrency(dashboard.AveragePerTab);
        EmptyLabel.IsVisible = allTabs.Count == 0;
        var openTabs = allTabs.Where(tab => !tab.IsClosed).OrderByDescending(tab => tab.ArrivedAt).ToArray();
        OpenTabsSection.IsVisible = openTabs.Length > 0;
        OpenTabsHintLabel.Text = openTabs.Length == 1 ? "1 em andamento" : $"{openTabs.Length} em andamento";

        OpenTabsList.Children.Clear();
        foreach (var tab in openTabs)
            OpenTabsList.Children.Add(CreateTabCard(tab));

        EstablishmentsList.Children.Clear();
        foreach (var establishment in dashboard.Establishments)
            EstablishmentsList.Children.Add(CreateSummaryCard(establishment.Name,
                $"{establishment.Visits} visita{(establishment.Visits == 1 ? "" : "s")} · média {FormatCurrency(establishment.Average)}",
                FormatCurrency(establishment.Total)));

        PeopleSummaryList.Children.Clear();
        foreach (var tab in allTabs.OrderByDescending(tab => tab.ArrivedAt))
            PeopleSummaryList.Children.Add(CreateTabPeopleSummary(tab));

        TabsList.Children.Clear();
        foreach (var tab in allTabs.Where(tab => tab.IsClosed).OrderByDescending(tab => tab.ArrivedAt))
            TabsList.Children.Add(CreateTabCard(tab));
    }

    private async void OnCreateTabClicked(object? sender, EventArgs e)
    {
        var establishment = await DisplayPromptAsync("Nova comanda", "Nome do estabelecimento", "Continuar", "Cancelar", "Ex.: Lanchonete Central");
        if (string.IsNullOrWhiteSpace(establishment)) return;
        var peopleText = await DisplayPromptAsync("Pessoas na mesa", "Informe os nomes separados por vírgula", "Criar", "Cancelar", "Ex.: Ana, Bruno, Caio");
        if (string.IsNullOrWhiteSpace(peopleText)) return;

        try
        {
            var createdTab = await _tabs.CreateAsync(establishment, peopleText.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries), DateTimeOffset.Now);
            await RefreshAsync();
            await OpenTabAsync(createdTab);
        }
        catch (ArgumentException exception)
        {
            await DisplayAlertAsync("Não foi possível criar", exception.Message, "Entendi");
        }
    }

    private async Task OpenTabAsync(TabSnapshot tab)
    {
        var latest = (await _tabs.GetAllAsync()).SingleOrDefault(item => item.Id == tab.Id) ?? tab;
        await Navigation.PushModalAsync(new TabPage(latest, _tabs, RefreshAsync, AddItemAsync, AddParticipantAsync, CloseTabAsync));
    }

    private async Task AddItemAsync(TabSnapshot tab)
    {
        var description = await DisplayPromptAsync("Novo item", "Descrição do lançamento", "Continuar", "Cancelar", "Ex.: Cerveja");
        if (string.IsNullOrWhiteSpace(description)) return;
        var priceText = await DisplayPromptAsync("Preço unitário", "Valor de uma unidade", "Continuar", "Cancelar", "0,00", keyboard: Keyboard.Numeric);
        if (!TryParseMoney(priceText, out var price) || price < 0)
        {
            await DisplayAlertAsync("Valor inválido", "Informe um preço igual ou maior que zero.", "Entendi");
            return;
        }
        var quantityText = await DisplayPromptAsync("Quantidade", "Unidades lançadas", "Adicionar", "Cancelar", "1", keyboard: Keyboard.Numeric);
        if (!int.TryParse(quantityText, out var quantity) || quantity <= 0)
        {
            await DisplayAlertAsync("Quantidade inválida", "Informe um número maior que zero.", "Entendi");
            return;
        }

        var participantIds = await SelectParticipantsAsync(tab.Participants.Where(person => person.IsActive).ToArray());
        if (participantIds is null) return;

        await _tabs.AddItemAsync(tab.Id, description, price, quantity, participantIds);
        await RefreshAsync();
    }

    private async Task AddParticipantAsync(TabSnapshot tab)
    {
        var name = await DisplayPromptAsync("Adicionar pessoa", "Nome da pessoa que chegou", "Adicionar", "Cancelar", "Ex.: Marina");
        if (string.IsNullOrWhiteSpace(name)) return;

        try
        {
            await _tabs.AddParticipantAsync(tab.Id, name);
            await RefreshAsync();
        }
        catch (ArgumentException exception)
        {
            await DisplayAlertAsync("Não foi possível adicionar", exception.Message, "Entendi");
        }
    }

    private async Task<IReadOnlyCollection<Guid>?> SelectParticipantsAsync(IReadOnlyCollection<ParticipantSnapshot> participants)
    {
        // Por padrão, o pedido é compartilhado por toda a mesa; desmarque exceções como quem não bebeu.
        var selected = participants.Select(person => person.Id).ToHashSet();
        while (true)
        {
            var options = participants.Select(person => $"{(selected.Contains(person.Id) ? "☑" : "☐")} {person.Name}")
                .Append("Confirmar seleção").ToArray();
            var choice = await DisplayActionSheetAsync("Quem consumiu este item?", "Cancelar", null, options);
            if (choice == "Cancelar" || choice is null) return null;
            if (choice == "Confirmar seleção")
            {
                if (selected.Count > 0) return selected.ToArray();
                await DisplayAlertAsync("Selecione alguém", "O item precisa ter ao menos uma pessoa.", "Entendi");
                continue;
            }

            var person = participants.FirstOrDefault(person => choice.EndsWith(person.Name, StringComparison.Ordinal));
            if (person is not null && !selected.Add(person.Id)) selected.Remove(person.Id);
        }
    }

    private async Task CloseTabAsync(TabSnapshot tab)
    {
        var confirm = await DisplayAlertAsync("Fechar conta", $"Total lançado: {FormatCurrency(tab.Total)}. Encerrar esta comanda agora?", "Fechar", "Continuar aberta");
        if (!confirm) return;
        await _tabs.CloseAsync(tab.Id, DateTimeOffset.Now);
        await RefreshAsync();
    }

    private async Task ShowDetailsAsync(TabSnapshot tab)
    {
        var lines = tab.Items.Select(item => $"• {item.Quantity} × {item.Description}: {FormatCurrency(item.UnitPrice * item.Quantity)}").ToList();
        lines.Insert(0, $"Chegada: {tab.ArrivedAt.ToLocalTime():dd/MM/yyyy HH:mm}");
        if (tab.ClosedAt.HasValue) lines.Insert(1, $"Fechamento: {tab.ClosedAt.Value.ToLocalTime():dd/MM/yyyy HH:mm}");
        lines.Add($"Total: {FormatCurrency(tab.Total)}");
        await DisplayAlertAsync(tab.EstablishmentName, string.Join(Environment.NewLine, lines), "Fechar");
    }

    private View CreateTabCard(TabSnapshot tab)
    {
        var status = tab.IsClosed ? "Encerrada" : "Aberta";
        var content = new VerticalStackLayout { Spacing = 10 };
        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        header.Add(new VerticalStackLayout
        {
            Spacing = 3,
            Children =
            {
                new Label { Text = tab.EstablishmentName, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = ForegroundColor },
            new Label { Text = $"{tab.ArrivedAt.ToLocalTime():dd/MM/yyyy HH:mm} · {tab.Participants.Count} pessoas · {status}", FontSize = 12, TextColor = MutedColor }
            }
        }, 0, 0);
        header.Add(new Label { Text = FormatCurrency(tab.Total), FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = AccentColor, VerticalOptions = LayoutOptions.Center }, 1, 0);
        content.Children.Add(header);

        var card = new Border
        {
            Padding = new Thickness(16, 14), StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 },
            BackgroundColor = CardColor, Content = content
        };
        var open = new TapGestureRecognizer();
        open.Tapped += async (_, _) => await OpenTabAsync(tab);
        header.GestureRecognizers.Add(open);
        return card;
    }

    private async Task ChangeItemQuantityAsync(Guid tabId, OrderItemSnapshot item, int quantity)
    {
        if (quantity == 0 && !await DisplayAlertAsync("Remover item", $"Remover {item.Description} da comanda?", "Remover", "Manter")) return;
        await _tabs.UpdateItemQuantityAsync(tabId, item.Id, quantity);
        await RefreshAsync();
    }

    private async Task EditItemPriceAsync(Guid tabId, OrderItemSnapshot item)
    {
        var value = await DisplayPromptAsync("Editar preço", $"Preço unitário de {item.Description}", "Salvar", "Cancelar",
            item.UnitPrice.ToString("0.00", CultureInfo.GetCultureInfo("pt-BR")), keyboard: Keyboard.Numeric);
        if (string.IsNullOrWhiteSpace(value)) return;
        if (!TryParseMoney(value, out var price) || price < 0)
        {
            await DisplayAlertAsync("Preço inválido", "Informe um valor igual ou maior que zero.", "Entendi");
            return;
        }
        await _tabs.UpdateItemPriceAsync(tabId, item.Id, price);
        await RefreshAsync();
    }

    private Border CreateSummaryCard(string title, string subtitle, string value)
    {
        var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        grid.Add(new VerticalStackLayout
        {
            Spacing = 3,
            Children =
            {
                new Label { Text = title, FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = ForegroundColor },
                new Label { Text = subtitle, FontSize = 12, TextColor = MutedColor }
            }
        }, 0, 0);
        grid.Add(new Label { Text = value, FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = AccentColor, VerticalOptions = LayoutOptions.Center }, 1, 0);
        return new Border
        {
            Padding = new Thickness(16, 14), StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 },
            BackgroundColor = CardColor, Content = grid
        };
    }

    private Border CreateTabPeopleSummary(TabSnapshot tab)
    {
        var content = new VerticalStackLayout { Spacing = 8 };
        var status = tab.IsClosed ? "Encerrada" : "Aberta";
        content.Children.Add(new Label
        {
            Text = $"{tab.EstablishmentName} · {tab.ArrivedAt.ToLocalTime():dd/MM/yyyy} · {status}",
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = ForegroundColor
        });

        foreach (var person in tab.Participants.OrderBy(person => person.Name, StringComparer.CurrentCultureIgnoreCase))
        {
            var consumed = TabService.CalculateParticipantTotal(tab, person.Id);
            var remaining = tab.IsClosed ? 0m : Math.Max(0m, consumed - person.SettledAmount);
            content.Children.Add(new Label
            {
                Text = $"{person.Name}{(person.IsActive ? string.Empty : " · saiu")}  |  Consumo {FormatCurrency(consumed)}  |  Falta {FormatCurrency(remaining)}",
            FontSize = 12,
            TextColor = MutedColor
            });
        }

        return new Border
        {
            Padding = new Thickness(16, 14),
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 18 },
            BackgroundColor = CardColor,
            Content = content
        };
    }

    private Color ForegroundColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#F1F5F9") : Color.FromArgb("#172033");
    private Color MutedColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#9AA8BF") : Color.FromArgb("#64748B");
    private Color CardColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#151C2E") : Colors.White;
    private Color AccentColor => Application.Current?.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#A5B4FC") : Color.FromArgb("#4F46E5");

    private void OnThemeClicked(object? sender, EventArgs e)
    {
        _selectedTheme = _selectedTheme switch { AppTheme.Unspecified => AppTheme.Dark, AppTheme.Dark => AppTheme.Light, _ => AppTheme.Unspecified };
        if (Application.Current is { } application)
            application.UserAppTheme = _selectedTheme;
        var label = _selectedTheme switch { AppTheme.Dark => "Escuro", AppTheme.Light => "Claro", _ => "Auto" };
        ThemeButton.Text = label;
        Preferences.Default.Set("user-app-theme", label);
        _ = RefreshAsync();
    }

    private static bool TryParseMoney(string? input, out decimal amount)
    {
        amount = 0;
        if (string.IsNullOrWhiteSpace(input)) return false;

        var value = input.Trim().Replace("R$", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
        var commaIndex = value.LastIndexOf(',');
        var dotIndex = value.LastIndexOf('.');
        if (commaIndex >= 0 && dotIndex >= 0)
        {
            var decimalSeparator = commaIndex > dotIndex ? ',' : '.';
            var groupSeparator = decimalSeparator == ',' ? '.' : ',';
            value = value.Replace(groupSeparator.ToString(), string.Empty, StringComparison.Ordinal)
                .Replace(decimalSeparator, '.');
        }
        else
        {
            value = value.Replace(',', '.');
        }

        return decimal.TryParse(value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount);
    }

    private static string FormatCurrency(decimal amount) => amount.ToString("C", CultureInfo.GetCultureInfo("pt-BR"));
}
