namespace Perfume.Domain.ValueObjects;

/// <summary>A snapshot of what was bought, taken at order time (name and price never change afterwards).</summary>
public sealed record OrderLine(
    Guid VariantId,
    string PerfumeNameAr,
    string PerfumeNameEn,
    string BrandNameAr,
    string BrandNameEn,
    int SizeMl,
    decimal UnitPrice,
    int Quantity);
