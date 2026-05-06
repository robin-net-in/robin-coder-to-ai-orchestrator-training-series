using System.Text;

namespace MealPlanner.Api.Features.ShoppingLists;

/// <summary>
/// Hand-rolled CSV export. No external packages.
/// </summary>
public static class CsvExporter
{
    private static readonly char[] InjectionPrefixes = { '=', '+', '-', '@', '\t', '\r' };
    private static readonly char[] QuoteRequiredChars = { ',', '"', '\r', '\n' };

    public static byte[] Export(ShoppingListDto list)
    {
        // UTF-8 BOM
        var bom = new byte[] { 0xEF, 0xBB, 0xBF };

        var sb = new StringBuilder();
        sb.Append("Ingredient,Quantity,Unit,Purchased\r\n");

        foreach (var item in list.Items)
        {
            var ingredientField = EscapeField(item.IngredientName);
            var quantityField = EscapeField(FormatQuantity(item.Quantity));
            var unitField = EscapeField(item.Unit ?? string.Empty);
            var purchasedField = EscapeField(item.IsPurchased ? "yes" : "no");

            sb.Append(ingredientField);
            sb.Append(',');
            sb.Append(quantityField);
            sb.Append(',');
            sb.Append(unitField);
            sb.Append(',');
            sb.Append(purchasedField);
            sb.Append("\r\n");
        }

        var csvBytes = Encoding.UTF8.GetBytes(sb.ToString());
        var result = new byte[bom.Length + csvBytes.Length];
        bom.CopyTo(result, 0);
        csvBytes.CopyTo(result, bom.Length);
        return result;
    }

    private static string FormatQuantity(decimal? quantity)
    {
        if (!quantity.HasValue) return string.Empty;
        // Trim trailing zeros, use invariant culture
        return quantity.Value.ToString("G29", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string EscapeField(string value)
    {
        // CSV-injection guard: prefix with single quote if first char is dangerous
        if (value.Length > 0 && InjectionPrefixes.Contains(value[0]))
            value = "'" + value;

        // Quote if contains , " \r \n or has leading/trailing whitespace
        bool needsQuoting = value.IndexOfAny(QuoteRequiredChars) >= 0
            || (value.Length > 0 && (char.IsWhiteSpace(value[0]) || char.IsWhiteSpace(value[^1])));

        if (!needsQuoting) return value;

        // Double internal quotes
        var escaped = value.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }
}
