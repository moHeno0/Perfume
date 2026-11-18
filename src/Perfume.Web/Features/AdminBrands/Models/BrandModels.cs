using System.ComponentModel.DataAnnotations;
using Perfume.Application.Catalog;

namespace Perfume.Web.Features.AdminBrands.Models;

public sealed class BrandForm
{
    [Required, StringLength(200)]
    public string NameAr { get; set; } = string.Empty;

    [Required, StringLength(200)]
    public string NameEn { get; set; } = string.Empty;

    [Required, StringLength(100)]
    [RegularExpression("^[a-z0-9]+(?:-[a-z0-9]+)*$",
        ErrorMessage = "Use lowercase letters, digits and single hyphens only (e.g. tom-ford).")]
    public string Slug { get; set; } = string.Empty;

    public BrandInput ToInput() => new(NameAr, NameEn, Slug);
}

public sealed record BrandsViewModel(IReadOnlyList<AdminBrandDto> Brands, BrandForm Form);

public sealed record BrandEditViewModel(AdminBrandDto Brand, BrandForm Form);
