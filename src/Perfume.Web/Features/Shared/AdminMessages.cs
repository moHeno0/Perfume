using Perfume.Application.Catalog;

namespace Perfume.Web.Features.Shared;

public static class AdminMessages
{
    public static string Describe(CatalogResult result, bool ar) => result.Outcome switch
    {
        CatalogOutcome.Ok => result.Message ?? (ar ? "تم الحفظ." : "Saved."),
        CatalogOutcome.NotFound => ar ? "العنصر غير موجود." : "Item not found.",
        CatalogOutcome.SlugTaken => ar ? "هذا الـ slug مستخدم بالفعل." : "That slug is already in use.",
        CatalogOutcome.BrandNotFound => ar ? "الماركة غير موجودة." : "Brand not found.",
        CatalogOutcome.Conflict => ar
            ? "تم تعديل البيانات من مستخدم آخر. حدّث الصفحة وحاول مرة أخرى."
            : "The data was changed by someone else. Refresh and try again.",
        _ => result.Message ?? (ar ? "قيم غير صحيحة." : "Invalid values.")
    };
}
