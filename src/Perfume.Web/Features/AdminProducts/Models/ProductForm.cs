using System.ComponentModel.DataAnnotations;
using Perfume.Application.Catalog;
using Perfume.Domain.Enums;

namespace Perfume.Web.Features.AdminProducts.Models;

public sealed class ProductForm
{
    [Required, StringLength(200)]
    public string NameAr { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string NameEn { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string DescriptionAr { get; set; } = string.Empty;

    [Required, StringLength(1000)]
    public string DescriptionEn { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$",
        ErrorMessage = "Use lowercase letters, digits and single hyphens only (e.g. dior-sauvage-edp).")]
    public string Slug { get; set; } = string.Empty;

    public Guid BrandId { get; set; }

    public Gender Gender { get; set; } = Gender.Unisex;

    public Concentration Concentration { get; set; } = Concentration.EauDeParfum;

    public ProductInput ToInput() =>
        new(NameAr, NameEn, DescriptionAr, DescriptionEn, Slug, BrandId, Gender, Concentration);

    public static ProductForm From(AdminProductDto p) => new()
    {
        NameAr = p.NameAr,
        NameEn = p.NameEn,
        DescriptionAr = p.DescriptionAr,
        DescriptionEn = p.DescriptionEn,
        Slug = p.Slug,
        BrandId = p.BrandId,
        Gender = p.Gender,
        Concentration = p.Concentration
    };
}
