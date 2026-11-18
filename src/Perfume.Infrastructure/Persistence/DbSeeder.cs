using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Perfume.Domain.Entities;
using Perfume.Domain.Enums;
using Perfume.Domain.ValueObjects;

namespace Perfume.Infrastructure.Persistence;

/// <summary>Development-only sample data. Prices are illustrative.</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        if (await db.Brands.AnyAsync(ct))
            return;

        var dior = new Brand(new LocalizedText("ديور", "Dior"), "dior");
        var chanel = new Brand(new LocalizedText("شانيل", "Chanel"), "chanel");
        var tomFord = new Brand(new LocalizedText("توم فورد", "Tom Ford"), "tom-ford");
        var lattafa = new Brand(new LocalizedText("لطافة", "Lattafa"), "lattafa");
        var rasasi = new Brand(new LocalizedText("رصاصي", "Rasasi"), "rasasi");

        db.Brands.AddRange(dior, chanel, tomFord, lattafa, rasasi);

        db.Perfumes.AddRange(
            Create(dior, "dior-sauvage-edp", "Sauvage Eau de Parfum", "سوفاج أو دي بارفان",
                "A fresh and spicy fragrance with bergamot and ambroxan.",
                "عطر منعش وحار برائحة البرغموت والأمبروكسان.",
                Gender.Men, Concentration.EauDeParfum,
                (60, 3200m, 15), (100, 4300m, 20), (200, 6300m, 8)),

            Create(chanel, "chanel-bleu-de-chanel-edp", "Bleu de Chanel Eau de Parfum", "بلو دي شانيل أو دي بارفان",
                "A woody aromatic scent with citrus opening and a cedar base.",
                "عطر خشبي عطري بافتتاحية حمضية وقاعدة من خشب الأرز.",
                Gender.Men, Concentration.EauDeParfum,
                (50, 4100m, 12), (100, 5600m, 10)),

            Create(chanel, "chanel-coco-mademoiselle-edp", "Coco Mademoiselle", "كوكو مادموزيل",
                "A sparkling oriental floral with orange, rose and patchouli.",
                "عطر شرقي زهري متألق بالبرتقال والورد والباتشولي.",
                Gender.Women, Concentration.EauDeParfum,
                (50, 4300m, 14), (100, 5900m, 9)),

            Create(dior, "dior-jadore-edp", "J'adore Eau de Parfum", "جادور أو دي بارفان",
                "A luminous floral bouquet of ylang-ylang, rose and jasmine.",
                "باقة زهرية مضيئة من الإيلنج إيلنج والورد والياسمين.",
                Gender.Women, Concentration.EauDeParfum,
                (50, 3900m, 11), (100, 5200m, 7)),

            Create(tomFord, "tom-ford-oud-wood-edp", "Oud Wood", "عود وود",
                "A rich, smoky blend of rare oud wood, sandalwood and vanilla.",
                "مزيج غني ودخاني من خشب العود النادر والصندل والفانيليا.",
                Gender.Unisex, Concentration.EauDeParfum,
                (50, 7900m, 5), (100, 10900m, 4)),

            Create(lattafa, "lattafa-khamrah-edp", "Khamrah", "خمرة",
                "A warm gourmand scent of cinnamon, dates and praline.",
                "عطر دافئ شهي برائحة القرفة والتمر والبرالين.",
                Gender.Unisex, Concentration.EauDeParfum,
                (100, 1450m, 30)),

            Create(rasasi, "rasasi-hawas-edp", "Hawas for Him", "هواس للرجال",
                "An aquatic fruity fragrance with apple, cinnamon and ambergris.",
                "عطر مائي فاكهي بالتفاح والقرفة والعنبر.",
                Gender.Men, Concentration.EauDeParfum,
                (100, 1700m, 18)),

            Create(lattafa, "lattafa-asad-edp", "Asad", "أسد",
                "A bold spicy-woody scent with pepper, tobacco and vanilla.",
                "عطر جريء حار خشبي بالفلفل والتبغ والفانيليا.",
                Gender.Men, Concentration.EauDeParfum,
                (100, 1300m, 25)));

        await db.SaveChangesAsync(ct);
    }

    private static PerfumeProduct Create(
        Brand brand, string slug,
        string nameEn, string nameAr,
        string descEn, string descAr,
        Gender gender, Concentration concentration,
        params (int Ml, decimal Price, int Stock)[] variants)
    {
        var product = new PerfumeProduct(
            new LocalizedText(nameAr, nameEn),
            new LocalizedText(descAr, descEn),
            slug, brand.Id, gender, concentration);

        foreach (var v in variants)
            product.AddVariant(v.Ml, new Money(v.Price), v.Stock);

        product.Publish();
        return product;
    }
}
