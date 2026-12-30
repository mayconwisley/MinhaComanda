using System.Globalization;
using System.Diagnostics;
using MinhaComanda.Modules.Tab.Application;
using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda;

public partial class MainPage : ContentPage
{
    private readonly TabService _tabs;
    private readonly GetDashboardReport _dashboard;
    private DashboardPeriodPreset _periodPreset = DashboardPeriodPreset.CurrentMonth;
    private int _refreshVersion;
    private bool _showFullHistory;
    private AppTheme _selectedTheme = AppTheme.Unspecified;

    public MainPage(TabService tabs, GetDashboardReport dashboard)
    {
        InitializeComponent();
        _tabs = tabs;
        _dashboard = dashboard;
        AppVersionLabel.Text = $"Versão {AppInfo.Current.VersionString}";
        ThemeButton.Text = Preferences.Default.Get("user-app-theme", "Auto");
        _selectedTheme = ThemeButton.Text switch
        {
            "Escuro" => AppTheme.Dark,
            "Claro" => AppTheme.Light,
            _ => AppTheme.Unspecified
        };
        UpdateThemeButtonAccessibility();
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
            await MessagePage.ShowAsync(Navigation, "Não foi possível carregar", "Não foi possível carregar os dados locais. Tente novamente.", "Fechar");
        }
    }

    private async Task RefreshAsync()
    {
        var version = ++_refreshVersion;
        var allTabs = await _tabs.GetAllAsync();
        var today = DateOnly.FromDateTime(DateTime.Now);
        var period = DashboardPeriod.FromPreset(_periodPreset, today);
        var dashboard = await _dashboard.ExecuteAsync(period, TimeZoneInfo.Local);
        if (version != _refreshVersion) return;
        TotalSpentLabel.Text = FormatCurrency(dashboard.TotalSpent);
        TabCountLabel.Text = dashboard.TabCount.ToString(CultureInfo.GetCultureInfo("pt-BR"));
        var openCount = allTabs.Count(tab => !tab.IsClosed);
        OpenCountLabel.Text = openCount == 1 ? "1 aberta agora" : $"{openCount} abertas agora";
        AverageLabel.Text = FormatCurrency(dashboard.AveragePerTab);
        RenderTrend(dashboard);
        RenderInsights(dashboard);
        EmptyLabel.IsVisible = allTabs.Count == 0;
        var openTabs = allTabs.Where(tab => !tab.IsClosed).OrderByDescending(tab => tab.ArrivedAt).ToArray();
        OpenTabsSection.IsVisible = openTabs.Length > 0;
        OpenTabsHintLabel.Text = openTabs.Length == 1 ? "1 em andamento" : $"{openTabs.Length} em andamento";

        OpenTabsList.Children.Clear();
        foreach (var tab in openTabs)
            OpenTabsList.Children.Add(CreateTabCard(tab));

        EstablishmentsList.SetCards(dashboard.Establishments.Select(establishment => CreateSummaryCard(establishment.Name,
                $"{establishment.Visits} visita{(establishment.Visits == 1 ? "" : "s")} · média {FormatCurrency(establishment.Average)}\nPermanência média: {VisitTimeText.Duration(establishment.AverageStay)} ({establishment.TimedVisits} com horário)",
                FormatCurrency(establishment.Total))));

        TabsList.Children.Clear();
        var tabsById = allTabs.ToDictionary(tab => tab.Id);
        var history = _showFullHistory
            ? allTabs.Where(tab => tab.IsClosed).OrderByDescending(tab => tab.ClosedAt)
            : dashboard.Recent.Where(recent => tabsById.ContainsKey(recent.Id)).Select(recent => tabsById[recent.Id]);
        foreach (var tab in history)
            TabsList.Children.Add(CreateTabCard(tab));

        HistoryButton.IsVisible = allTabs.Any(tab => tab.IsClosed);
        HistoryButton.Text = _showFullHistory ? "Mostrar recentes do período" : "Ver histórico completo";
        PeriodEmptyLabel.IsVisible = !_showFullHistory && dashboard.TabCount == 0;

    }

    private async void OnHistoryClicked(object? sender, EventArgs e)
    {
        _showFullHistory = !_showFullHistory;
        await RefreshAsync();
    }

    private async void OnPeriodClicked(object? sender, EventArgs e)
    {
        try
        {
            var selected = await DashboardPeriodPage.ShowAsync(Navigation, _periodPreset);
            if (selected is null || selected == _periodPreset) return;
            _periodPreset = selected.Value;
            PeriodButton.Text = $"{DashboardPeriodPage.GetTitle(_periodPreset)}  ⌄";
            _showFullHistory = false;
            await RefreshAsync();
        }
        catch (Exception exception)
        {
            Debug.WriteLine($"Falha ao atualizar o período: {exception}");
            await MessagePage.ShowAsync(Navigation, "Não foi possível atualizar", "Não foi possível atualizar o painel. Tente novamente.", "Fechar");
        }
    }

    private void RenderTrend(DashboardReport report)
    {
        TrendSection.IsVisible = report.Trend.Count > 0;
        TrendHint.Text = report.MonthlyTrend ? "Totais por mês" : "Totais por dia";
        TrendList.Children.Clear();
        var maximum = report.Trend.Count == 0 ? 0m : report.Trend.Max(point => point.Total);
        foreach (var point in report.Trend)
        {
            var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            row.Add(new Label
            {
                Text = point.Date.ToString(report.MonthlyTrend ? "MM/yyyy" : "dd/MM/yyyy", CultureInfo.GetCultureInfo("pt-BR")),
                TextColor = MutedColor, FontSize = VisualScale.Caption
            }, 0, 0);
            row.Add(new Label { Text = FormatCurrency(point.Total), TextColor = ForegroundColor, FontSize = VisualScale.Small }, 1, 0);
            var bar = new ProgressBar
            {
                Progress = maximum == 0 ? 0 : (double)(point.Total / maximum),
                ProgressColor = AccentColor
            };
            SemanticProperties.SetDescription(bar, $"Gasto: {FormatCurrency(point.Total)}");
            TrendList.Children.Add(new VerticalStackLayout { Spacing = 4, Children = { row, bar } });
        }
    }

    private void RenderInsights(DashboardReport report)
    {
        ComparisonSection.IsVisible = report.Comparison is not null;
        if (report.Comparison is { } comparison)
        {
            var culture = CultureInfo.GetCultureInfo("pt-BR");
            var percentage = comparison.Percentage is { } value
                ? value.ToString("+0.0;-0.0;0.0", culture) + "%"
                : "Sem base percentual";
            ComparisonValue.Text = $"{FormatCurrency(comparison.Difference)} · {percentage}";
            ComparisonHint.Text = $"Período anterior: {comparison.Period.Start:dd/MM/yyyy} a {comparison.Period.End:dd/MM/yyyy} · {FormatCurrency(comparison.PreviousTotal)}";
        }

        PeopleSection.IsVisible = report.People.Count > 0;
        PeopleSummaryList.SetCards(report.People.Select(person => CreateSummaryCard(person.Name,
                $"{person.TabCount} comanda{(person.TabCount == 1 ? "" : "s")}\nPermanência média: {VisitTimeText.Duration(person.AverageStay)} ({person.TimedVisits} com horário)", FormatCurrency(person.Total))));

        ItemsSection.IsVisible = report.Items.Count > 0;
        ItemsSummaryList.SetCards(report.Items.Select(item => CreateSummaryCard(item.Description,
                $"{item.Quantity} unidade(s) · {item.TabCount} comanda(s)", FormatCurrency(item.Total))));
    }

    private async void OnCreateTabClicked(object? sender, EventArgs e)
    {
        var establishment = await EntryPromptPage.ShowAsync(Navigation, "Nova comanda", "Qual estabelecimento vamos registrar?", "Continuar", "Ex.: Lanchonete Central");
        if (string.IsNullOrWhiteSpace(establishment)) return;
        var peopleText = await EntryPromptPage.ShowAsync(Navigation, "Pessoas na mesa", "Separe os nomes por vírgula.", "Criar comanda", "Ex.: Ana, Bruno, Caio");
        if (string.IsNullOrWhiteSpace(peopleText)) return;

        try
        {
            var createdTab = await _tabs.CreateAsync(establishment, peopleText.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries), DateTimeOffset.Now);
            await RefreshAsync();
            await OpenTabAsync(createdTab);
        }
        catch (ArgumentException exception)
        {
            await MessagePage.ShowAsync(Navigation, "Não foi possível criar", exception.Message);
        }
    }

    private async Task OpenTabAsync(TabSnapshot tab)
    {
        var latest = (await _tabs.GetAllAsync()).SingleOrDefault(item => item.Id == tab.Id) ?? tab;
        await Navigation.PushModalAsync(new TabPage(latest, _tabs, RefreshAsync, AddItemAsync, AddParticipantAsync, CloseTabAsync));
    }

    private async Task AddItemAsync(TabSnapshot tab)
    {
        var item = await ItemEntryPage.ShowAsync(Navigation);
        if (item is null) return;

        var participantIds = await SelectParticipantsAsync(tab.Participants.Where(person => person.IsActive).ToArray());
        if (participantIds is null) return;

        await _tabs.AddItemAsync(tab.Id, item.Description, item.UnitPrice, item.Quantity, participantIds);
        await RefreshAsync();
    }

    private async Task AddParticipantAsync(TabSnapshot tab)
    {
        var name = await EntryPromptPage.ShowAsync(Navigation, "Adicionar pessoa", "Qual é o nome de quem chegou?", "Adicionar pessoa", "Ex.: Marina");
        if (string.IsNullOrWhiteSpace(name)) return;

        try
        {
            await _tabs.AddParticipantAsync(tab.Id, name, DateTimeOffset.Now);
            await RefreshAsync();
        }
        catch (ArgumentException exception)
        {
            await MessagePage.ShowAsync(Navigation, "Não foi possível adicionar", exception.Message);
        }
    }

    private async Task<IReadOnlyCollection<Guid>?> SelectParticipantsAsync(IReadOnlyCollection<ParticipantSnapshot> participants)
    {
        // Por padrão, o pedido é compartilhado por toda a mesa; desmarque exceções como quem não bebeu.
        return await ParticipantPickerPage.ShowAsync(Navigation, "Quem consumiu este item?", participants);
    }

    private async Task CloseTabAsync(TabSnapshot tab)
    {
        var confirm = await CloseTabPage.ShowAsync(Navigation, tab);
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
        await MessagePage.ShowAsync(Navigation, tab.EstablishmentName, string.Join(Environment.NewLine, lines), "Fechar");
    }

    private View CreateTabCard(TabSnapshot tab)
    {
        var status = tab.IsClosed ? "Encerrada" : "Aberta";
        var content = new VerticalStackLayout { Spacing = VisualScale.Space8 };
        var header = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
        header.Add(new VerticalStackLayout
        {
            Spacing = VisualScale.Space8,
            Children =
            {
                new Label { Text = tab.EstablishmentName, FontSize = VisualScale.Body, FontAttributes = FontAttributes.Bold, TextColor = ForegroundColor },
            new Label { Text = $"{tab.ArrivedAt.ToLocalTime():dd/MM/yyyy HH:mm} · {tab.Participants.Count} pessoas · {status}", FontSize = VisualScale.Caption, TextColor = MutedColor }
            }
        }, 0, 0);
        header.Add(new Label { Text = FormatCurrency(tab.Total), FontSize = VisualScale.Body, FontAttributes = FontAttributes.Bold, TextColor = AccentColor, VerticalOptions = LayoutOptions.Center }, 1, 0);
        content.Children.Add(header);

        var card = new Border
        {
            Padding = new Thickness(16), StrokeThickness = 1,
            Stroke = AccentColor.WithAlpha(0.20f),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 24 },
            BackgroundColor = CardColor.WithAlpha(0.92f), Content = content
        };
        var openButton = new Button
        {
            Text = "Abrir comanda",
            FontSize = VisualScale.Small,
            HorizontalOptions = LayoutOptions.Start,
            BackgroundColor = Colors.Transparent,
            TextColor = AccentColor,
            Padding = new Thickness(0, 8)
        };
        SemanticProperties.SetDescription(openButton, $"Abrir comanda de {tab.EstablishmentName}");
        SemanticProperties.SetHint(openButton, $"Status: {status}. Total: {FormatCurrency(tab.Total)}.");
        openButton.Clicked += async (_, _) => await OpenTabAsync(tab);
        content.Children.Add(openButton);
        return card;
    }

    private async Task ChangeItemQuantityAsync(Guid tabId, OrderItemSnapshot item, int quantity)
    {
        if (quantity == 0 && !await MessagePage.ConfirmAsync(Navigation, "Remover item", $"Remover {item.Description} da comanda?", "Remover", "Manter", isDestructive: true)) return;
        await _tabs.UpdateItemQuantityAsync(tabId, item.Id, quantity);
        await RefreshAsync();
    }

    private async Task EditItemPriceAsync(Guid tabId, OrderItemSnapshot item)
    {
        var value = await EntryPromptPage.ShowAsync(Navigation, "Editar preço", $"Preço unitário de {item.Description}.", "Salvar",
            "0,00", item.UnitPrice.ToString("0.00", CultureInfo.GetCultureInfo("pt-BR")), Keyboard.Numeric);
        if (string.IsNullOrWhiteSpace(value)) return;
        if (!MoneyInputParser.TryParse(value, out var price) || price < 0)
        {
            await MessagePage.ShowAsync(Navigation, "Preço inválido", "Informe um valor igual ou maior que zero.");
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
            Spacing = VisualScale.Space8,
            Children =
            {
                new Label { Text = title, FontSize = VisualScale.Body, FontAttributes = FontAttributes.Bold, TextColor = ForegroundColor },
                new Label { Text = subtitle, FontSize = VisualScale.Caption, TextColor = MutedColor }
            }
        }, 0, 0);
        grid.Add(new Label { Text = value, FontSize = VisualScale.Body, FontAttributes = FontAttributes.Bold, TextColor = AccentColor, VerticalOptions = LayoutOptions.Center }, 1, 0);
        return new Border
        {
            Padding = new Thickness(16), StrokeThickness = 1,
            Stroke = AccentColor.WithAlpha(0.20f),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 24 },
            BackgroundColor = CardColor.WithAlpha(0.92f), Content = grid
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
        UpdateThemeButtonAccessibility();
        Preferences.Default.Set("user-app-theme", label);
        _ = RefreshAsync();
    }

    private void UpdateThemeButtonAccessibility()
    {
        var label = ThemeButton.Text;
        SemanticProperties.SetDescription(ThemeButton, $"Tema atual: {label}.");
        SemanticProperties.SetHint(ThemeButton, "Toque para alternar entre tema automático, claro e escuro.");
    }

    private async void OnPrivacyPolicyClicked(object? sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(PrivacyPolicyPage));
    }

    private static string FormatCurrency(decimal amount) =>
        amount.ToString("C", CultureInfo.GetCultureInfo("pt-BR"));

}
