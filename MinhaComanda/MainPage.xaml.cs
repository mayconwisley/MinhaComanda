using System.Globalization;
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
        Application.Current!.UserAppTheme = _selectedTheme;
        Loaded += async (_, _) => await RefreshAsync();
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

        EstablishmentsList.Children.Clear();
        foreach (var establishment in dashboard.Establishments)
            EstablishmentsList.Children.Add(CreateSummaryCard(establishment.Name,
                $"{establishment.Visits} visita{(establishment.Visits == 1 ? "" : "s")} · média {FormatCurrency(establishment.Average)}",
                FormatCurrency(establishment.Total)));

        PeopleSummaryList.Children.Clear();
        foreach (var person in dashboard.People)
            PeopleSummaryList.Children.Add(CreateSummaryCard(person.Name,
                $"Participou de {person.TabCount} comanda{(person.TabCount == 1 ? "" : "s")}", FormatCurrency(person.Total)));

        TabsList.Children.Clear();
        foreach (var tab in allTabs.OrderByDescending(tab => tab.ArrivedAt))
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
            await _tabs.CreateAsync(establishment, peopleText.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries), DateTimeOffset.Now);
            await RefreshAsync();
        }
        catch (ArgumentException exception)
        {
            await DisplayAlertAsync("Não foi possível criar", exception.Message, "Entendi");
        }
    }

    private async Task OpenTabAsync(TabSnapshot tab)
    {
        var status = tab.IsClosed ? $"Encerrada às {tab.ClosedAt!.Value.ToLocalTime():HH:mm}" : "Em andamento";
        var actions = tab.IsClosed ? new[] { "Ver detalhes" } : new[] { "Adicionar item", "Fechar conta" };
        var action = await DisplayActionSheetAsync($"{tab.EstablishmentName} · {status}", "Voltar", null, actions);

        if (!tab.IsClosed && action == "Adicionar item") await AddItemAsync(tab);
        else if (!tab.IsClosed && action == "Fechar conta") await CloseTabAsync(tab);
        else if (action == "Ver detalhes") await ShowDetailsAsync(tab);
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

        var participantIds = new List<Guid>();
        foreach (var person in tab.Participants)
            if (await DisplayAlertAsync("Quem consumiu?", $"{person.Name} participa deste item?", "Sim", "Não"))
                participantIds.Add(person.Id);
        if (participantIds.Count == 0) return;

        await _tabs.AddItemAsync(tab.Id, description, price, quantity, participantIds);
        await RefreshAsync();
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
        var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        grid.Add(new VerticalStackLayout
        {
            Spacing = 3,
            Children =
            {
                new Label { Text = tab.EstablishmentName, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = ForegroundColor },
                new Label { Text = $"{tab.ArrivedAt.ToLocalTime():dd/MM/yyyy HH:mm} · {tab.Participants.Count} pessoas · {status}", FontSize = 11, TextColor = Color.FromArgb("#858C87") }
            }
        }, 0, 0);
        grid.Add(new Label { Text = FormatCurrency(tab.Total), FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = AccentColor, VerticalOptions = LayoutOptions.Center }, 1, 0);
        var card = new Border
        {
            Padding = new Thickness(14, 12), StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 13 },
            BackgroundColor = CardColor, Content = grid
        };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) => await OpenTabAsync(tab);
        card.GestureRecognizers.Add(tap);
        return card;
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
                new Label { Text = subtitle, FontSize = 11, TextColor = Color.FromArgb("#858C87") }
            }
        }, 0, 0);
        grid.Add(new Label { Text = value, FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = AccentColor, VerticalOptions = LayoutOptions.Center }, 1, 0);
        return new Border
        {
            Padding = new Thickness(14, 11), StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 13 },
            BackgroundColor = CardColor, Content = grid
        };
    }

    private Color ForegroundColor => Application.Current!.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#F1F3F1") : Color.FromArgb("#202522");
    private Color CardColor => Application.Current!.RequestedTheme == AppTheme.Dark ? Color.FromArgb("#191E1A") : Colors.White;
    private static Color AccentColor => Color.FromArgb("#5E8B68");

    private void OnThemeClicked(object? sender, EventArgs e)
    {
        _selectedTheme = _selectedTheme switch { AppTheme.Unspecified => AppTheme.Dark, AppTheme.Dark => AppTheme.Light, _ => AppTheme.Unspecified };
        Application.Current!.UserAppTheme = _selectedTheme;
        var label = _selectedTheme switch { AppTheme.Dark => "Escuro", AppTheme.Light => "Claro", _ => "Auto" };
        ThemeButton.Text = label;
        Preferences.Default.Set("user-app-theme", label);
        _ = RefreshAsync();
    }

    private static bool TryParseMoney(string? value, out decimal amount) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.GetCultureInfo("pt-BR"), out amount) ||
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);

    private static string FormatCurrency(decimal amount) => amount.ToString("C", CultureInfo.GetCultureInfo("pt-BR"));
}
