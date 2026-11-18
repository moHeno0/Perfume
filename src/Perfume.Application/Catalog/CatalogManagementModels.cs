using Perfume.Domain.Enums;

namespace Perfume.Application.Catalog;

public sealed record ProductInput(
    string NameAr,
    string NameEn,
    string DescriptionAr,
    string DescriptionEn,
    string Slug,
    Guid BrandId,
    Gender Gender,
    Concentration Concentration);

public sealed record BrandInput(string NameAr, string NameEn, string Slug);

public enum CatalogOutcome
{
    Ok,
    NotFound,
    SlugTaken,
    BrandNotFound,
    Invalid,
    Conflict
}

public sealed record CatalogResult(CatalogOutcome Outcome, Guid? Id = null, string? Message = null)
{
    public bool Success => Outcome == CatalogOutcome.Ok;

    public static CatalogResult Ok(Guid? id = null) => new(CatalogOutcome.Ok, id);
    public static CatalogResult NotFound() => new(CatalogOutcome.NotFound);
    public static CatalogResult SlugTaken() => new(CatalogOutcome.SlugTaken);
    public static CatalogResult BrandNotFound() => new(CatalogOutcome.BrandNotFound);
    public static CatalogResult Invalid(string message) => new(CatalogOutcome.Invalid, null, message);
    public static CatalogResult Conflict() => new(CatalogOutcome.Conflict);
}
