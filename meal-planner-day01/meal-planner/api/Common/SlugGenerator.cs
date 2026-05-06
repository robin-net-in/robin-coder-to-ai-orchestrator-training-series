using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace MealPlanner.Api.Common;

public static partial class SlugGenerator
{
    [GeneratedRegex(@"[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex NonSlugChars();

    public static string FromTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        var normalized = title.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
                sb.Append(ch);
        }
        var ascii = sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        var slug = NonSlugChars().Replace(ascii, "-").Trim('-');
        return slug.Length > 220 ? slug[..220] : slug;
    }

    public static bool IsValidSlug(string slug) =>
        !string.IsNullOrWhiteSpace(slug)
        && NonSlugChars().Replace(slug, "-") == slug
        && !slug.StartsWith('-') && !slug.EndsWith('-');
}
