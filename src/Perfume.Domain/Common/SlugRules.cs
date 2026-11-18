using System.Text.RegularExpressions;

namespace Perfume.Domain.Common;

public static class SlugRules
{
    private static readonly Regex Pattern =
        new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static bool IsValid(string? slug) =>
        !string.IsNullOrWhiteSpace(slug) &&
        slug.Trim().Length <= 150 &&
        Pattern.IsMatch(slug.Trim().ToLowerInvariant());
}
