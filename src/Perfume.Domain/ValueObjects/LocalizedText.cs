using Perfume.Domain.Common;

namespace Perfume.Domain.ValueObjects;

public sealed record LocalizedText
{
    public string Ar { get; }
    public string En { get; }

    // For EF Core
    private LocalizedText() { Ar = string.Empty; En = string.Empty; }

    public LocalizedText(string ar, string en, int maxLength = 200)
    {
        Ar = Guard.NotEmpty(ar, "Arabic text", maxLength);
        En = Guard.NotEmpty(en, "English text", maxLength);
    }

    public string Get(string cultureName) =>
        cultureName.StartsWith("ar", StringComparison.OrdinalIgnoreCase) ? Ar : En;
}
