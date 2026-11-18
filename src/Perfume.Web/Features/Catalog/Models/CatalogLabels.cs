using System.Globalization;
using Perfume.Domain.Enums;

namespace Perfume.Web.Features.Catalog.Models;

public static class CatalogLabels
{
    public static string For(Gender gender, bool ar) => gender switch
    {
        Gender.Men => ar ? "رجالي" : "Men",
        Gender.Women => ar ? "حريمي" : "Women",
        _ => ar ? "للجنسين" : "Unisex"
    };

    public static string For(Concentration concentration, bool ar) => concentration switch
    {
        Concentration.EauDeCologne => ar ? "أو دي كولونيا" : "Eau de Cologne",
        Concentration.EauDeToilette => ar ? "أو دي تواليت" : "Eau de Toilette",
        Concentration.EauDeParfum => ar ? "أو دي بارفان" : "Eau de Parfum",
        _ => ar ? "بارفان" : "Parfum"
    };

    /// <summary>Liquid colour used by the bottle illustration and the 3D bottle.</summary>
    public static string Accent(Gender gender) => gender switch
    {
        Gender.Men => "#3b6ea5",
        Gender.Women => "#d98fa8",
        _ => "#c98a3b"
    };

    /// <summary>Formats "1,450 EGP" (or "1,450 ج.م") so it reads correctly in both LTR and RTL.</summary>
    public static string Money(decimal amount, string? currency, bool ar)
    {
        var number = amount.ToString(amount % 1 == 0 ? "N0" : "N2", CultureInfo.InvariantCulture);
        var code = string.IsNullOrWhiteSpace(currency) ? "EGP" : currency;
        var symbol = ar && code == "EGP" ? "ج.م" : code;
        return $"{number} {symbol}";
    }
}
