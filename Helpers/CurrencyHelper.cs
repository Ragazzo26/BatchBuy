using System.Globalization;
using System.Text.RegularExpressions;

namespace BatchBuy.Helpers;

public static partial class CurrencyHelper
{
    public static readonly CultureInfo TurkishCulture = new("tr-TR");

    public static decimal RoundMoney(decimal value)
        => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static decimal CalculateAmount(int quantity, decimal unitPrice, decimal discountPercentage)
    {
        if (quantity < 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Adet negatif olamaz.");
        if (unitPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Birim fiyat negatif olamaz.");
        if (discountPercentage < 0 || discountPercentage >= 100)
            throw new ArgumentOutOfRangeException(nameof(discountPercentage), "İndirim oranı 0 ile 100 arasında olmalıdır.");

        return RoundMoney(quantity * unitPrice * (1m - discountPercentage / 100m));
    }

    public static string FormatTry(decimal amount)
        => $"{RoundMoney(amount).ToString("N2", TurkishCulture)} ₺";

    public static bool TryParseTurkishDecimal(string? input, out decimal result)
    {
        result = 0m;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var cleaned = input
            .Replace("₺", string.Empty, StringComparison.Ordinal)
            .Replace("TL", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

        // Standard Turkish format: 1.250,50
        if (decimal.TryParse(cleaned, NumberStyles.Number, TurkishCulture, out result))
            return true;

        // Fallback if user entered simple dot-decimal without thousands separator (e.g., 125.50)
        if (!cleaned.Contains(',') && cleaned.Count(c => c == '.') == 1 &&
            decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out result))
            return true;

        return false;
    }

    public static string NormalizeAddressKey(string city, string district, string streetLine, string postalCode)
    {
        static string NormalizePart(string value)
        {
            var collapsed = MultiSpaceRegex().Replace((value ?? string.Empty).Trim(), " ");
            return collapsed.ToUpper(TurkishCulture);
        }

        return string.Join("|",
            NormalizePart(city),
            NormalizePart(district),
            NormalizePart(streetLine),
            NormalizePart(postalCode));
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultiSpaceRegex();
}
