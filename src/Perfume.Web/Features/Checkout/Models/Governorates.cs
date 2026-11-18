namespace Perfume.Web.Features.Checkout.Models;

public sealed record Governorate(string En, string Ar);

public static class Governorates
{
    public static readonly IReadOnlyList<Governorate> All = new List<Governorate>
    {
        new("Cairo", "القاهرة"), new("Giza", "الجيزة"), new("Alexandria", "الإسكندرية"),
        new("Dakahlia", "الدقهلية"), new("Red Sea", "البحر الأحمر"), new("Beheira", "البحيرة"),
        new("Fayoum", "الفيوم"), new("Gharbia", "الغربية"), new("Ismailia", "الإسماعيلية"),
        new("Menofia", "المنوفية"), new("Minya", "المنيا"), new("Qaliubiya", "القليوبية"),
        new("New Valley", "الوادي الجديد"), new("Suez", "السويس"), new("Aswan", "أسوان"),
        new("Assiut", "أسيوط"), new("Beni Suef", "بني سويف"), new("Port Said", "بورسعيد"),
        new("Damietta", "دمياط"), new("Sharkia", "الشرقية"), new("South Sinai", "جنوب سيناء"),
        new("Kafr El Sheikh", "كفر الشيخ"), new("Matrouh", "مطروح"), new("Luxor", "الأقصر"),
        new("Qena", "قنا"), new("North Sinai", "شمال سيناء"), new("Sohag", "سوهاج")
    };

    public static bool IsValid(string? value) =>
        !string.IsNullOrWhiteSpace(value) && All.Any(g => g.En == value);
}
