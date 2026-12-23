using System.Globalization;
using MinhaComanda.Modules.Tab.Domain;

namespace MinhaComanda;

public partial class MainPage : ContentPage
{
    private readonly List<Person> _people = [];
    private readonly List<LineItem> _items = [];
    private AppTheme _selectedTheme = AppTheme.Unspecified;

    public MainPage()
    {
        InitializeComponent();
        Render();
    }

    private async void OnAddPersonClicked(object? sender, EventArgs e)
    {
        var name = await DisplayPromptAsync("Adicionar pessoa", "Nome da pessoa", "Adicionar", "Cancelar", "Ex.: Ana");
        if (string.IsNullOrWhiteSpace(name)) return;
        _people.Add(new Person(Guid.NewGuid(), name.Trim()));
        Render();
    }

    private async void OnAddItemClicked(object? sender, EventArgs e)
    {
        if (_people.Count == 0)
        {
            await DisplayAlertAsync("Adicione pessoas", "Cadastre pelo menos uma pessoa antes de lançar um item.", "Entendi");
            return;
        }

        var description = await DisplayPromptAsync("Novo item", "O que foi lançado?", "Continuar", "Cancelar", "Ex.: Cerveja");
        if (string.IsNullOrWhiteSpace(description)) return;
        var priceText = await DisplayPromptAsync("Preço unitário", "Informe o valor de uma unidade.", "Continuar", "Cancelar", "0,00", keyboard: Keyboard.Numeric);
        if (!TryParseMoney(priceText, out var price) || price < 0)
        {
            await DisplayAlertAsync("Valor inválido", "Informe um preço igual ou maior que zero.", "Entendi");
            return;
        }

        var quantityText = await DisplayPromptAsync("Quantidade", "Quantas unidades foram lançadas?", "Continuar", "Cancelar", "1", keyboard: Keyboard.Numeric);
        if (!int.TryParse(quantityText, out var quantity) || quantity <= 0)
        {
            await DisplayAlertAsync("Quantidade inválida", "Informe uma quantidade maior que zero.", "Entendi");
            return;
        }

        var selectedPeople = await SelectParticipantsAsync();
        if (selectedPeople is null || selectedPeople.Count == 0) return;
        var result = OrderItem.Create(description, price, quantity, selectedPeople.Select(person => person.Id));
        if (!result.IsSuccess) return;
        _items.Add(new LineItem(result.Value!, selectedPeople));
        Render();
    }

    private async Task<List<Person>?> SelectParticipantsAsync()
    {
        var selected = new List<Person>();
        foreach (var person in _people)
        {
            var answer = await DisplayAlertAsync("Quem consumiu?", $"{person.Name} participa deste item?", "Sim", "Não");
            if (answer) selected.Add(person);
        }
        if (selected.Count == 0)
            await DisplayAlertAsync("Selecione participantes", "O item precisa ser dividido entre pelo menos uma pessoa.", "Entendi");
        return selected;
    }

    private void OnThemeClicked(object? sender, EventArgs e)
    {
        _selectedTheme = _selectedTheme switch
        {
            AppTheme.Unspecified => AppTheme.Dark,
            AppTheme.Dark => AppTheme.Light,
            _ => AppTheme.Unspecified
        };
        Application.Current!.UserAppTheme = _selectedTheme;
        ((Button)sender!).Text = _selectedTheme switch { AppTheme.Dark => "Escuro", AppTheme.Light => "Claro", _ => "Auto" };
    }

    private void Render()
    {
        PeopleList.Children.Clear();
        foreach (var person in _people)
            PeopleList.Children.Add(new Border
            {
                Padding = new Thickness(13, 8), StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 16 },
                BackgroundColor = Color.FromArgb("#EAF3EC"),
                Content = new Label { Text = person.Name, FontSize = 13, TextColor = Color.FromArgb("#426B4B"), VerticalOptions = LayoutOptions.Center }
            });

        ItemsList.Children.Clear();
        foreach (var line in _items)
        {
            var participants = string.Join(", ", line.People.Select(person => person.Name));
            var dark = Application.Current!.RequestedTheme == AppTheme.Dark;
            var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            grid.Add(new VerticalStackLayout
            {
                Spacing = 3,
                Children =
                {
                    new Label { Text = $"{line.Item.Quantity} × {line.Item.Description}", FontAttributes = FontAttributes.Bold, FontSize = 15, TextColor = dark ? Color.FromArgb("#F1F3F1") : Color.FromArgb("#202522") },
                    new Label { Text = $"Dividido por {participants}", FontSize = 12, TextColor = Color.FromArgb("#858C87"), LineBreakMode = LineBreakMode.TailTruncation }
                }
            }, 0, 0);
            grid.Add(new Label { Text = FormatCurrency(line.Item.Total), FontAttributes = FontAttributes.Bold, FontSize = 15, TextColor = Color.FromArgb("#5E8B68"), VerticalOptions = LayoutOptions.Center }, 1, 0);
            ItemsList.Children.Add(new Border
            {
                Padding = new Thickness(15, 13), StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 15 },
                BackgroundColor = dark ? Color.FromArgb("#191C1F") : Colors.White, Content = grid
            });
        }

        TotalLabel.Text = FormatCurrency(_items.Sum(line => line.Item.Total));
        PeopleCountLabel.Text = $"{_people.Count} pessoa{(_people.Count == 1 ? "" : "s")}";
        EmptyLabel.IsVisible = _items.Count == 0;
        SummarySection.IsVisible = _items.Count > 0;
        RenderSummary();
    }

    private void RenderSummary()
    {
        SummaryList.Children.Clear();
        var dark = Application.Current!.RequestedTheme == AppTheme.Dark;
        foreach (var person in _people)
        {
            var amount = _items.Sum(line => ParticipantShare.Split(line.Item).GetValueOrDefault(person.Id));
            var grid = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
            grid.Add(new Label { Text = person.Name, FontSize = 14, TextColor = dark ? Color.FromArgb("#F1F3F1") : Color.FromArgb("#202522"), VerticalOptions = LayoutOptions.Center }, 0, 0);
            grid.Add(new Label { Text = FormatCurrency(amount), FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#5E8B68"), VerticalOptions = LayoutOptions.Center }, 1, 0);
            SummaryList.Children.Add(new Border
            {
                Padding = new Thickness(14, 11), StrokeThickness = 0,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                BackgroundColor = dark ? Color.FromArgb("#191C1F") : Colors.White, Content = grid
            });
        }
    }

    private static bool TryParseMoney(string? value, out decimal amount) =>
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.GetCultureInfo("pt-BR"), out amount) ||
        decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out amount);

    private static string FormatCurrency(decimal amount) => amount.ToString("C", CultureInfo.GetCultureInfo("pt-BR"));
    private sealed record Person(Guid Id, string Name);
    private sealed record LineItem(OrderItem Item, IReadOnlyCollection<Person> People);
}

