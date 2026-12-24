using System.Globalization;

namespace MinhaComanda.Modules.Tab.Application;

public static class MoneyInputParser
{
    private static readonly CultureInfo InvariantCulture = CultureInfo.InvariantCulture;

    public static bool IsZeroPlaceholder(string? input) =>
        string.Equals(input?.Trim(), "0,00", StringComparison.Ordinal);

    public static bool TryParse(string? input, out decimal amount)
    {
        amount = 0;
        if (string.IsNullOrWhiteSpace(input)) return false;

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

        return decimal.TryParse(value, NumberStyles.AllowDecimalPoint, InvariantCulture, out amount);
    }
}
