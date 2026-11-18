using Perfume.Application.Catalog;

namespace Perfume.Web.Features.AdminProducts.Models;

public sealed record AdminProductListViewModel(
    PagedResult<AdminProductListItemDto> Result,
    string? Search);

public sealed class ProductEditViewModel
{
    public ProductEditViewModel(
        ProductForm form, IReadOnlyList<AdminBrandDto> brands, AdminProductDto? product)
    {
        Form = form;
        Brands = brands;
        Product = product;
    }

    public ProductForm Form { get; }
    public IReadOnlyList<AdminBrandDto> Brands { get; }

    /// <summary>Null while creating a new product.</summary>
    public AdminProductDto? Product { get; }
}
