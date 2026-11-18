using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Perfume.Application.Catalog;
using Perfume.Domain.Enums;
using Perfume.Web.Features.AdminProducts.Models;
using Perfume.Web.Features.Shared;

namespace Perfume.Web.Features.AdminProducts;

[Route("admin/products")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminProductsController : Controller
{
    private const int PageSize = 20;

    private readonly IAdminCatalogQueries _queries;
    private readonly CatalogManagementService _service;
    private readonly ProductImageService _images;

    public AdminProductsController(
        IAdminCatalogQueries queries, CatalogManagementService service, ProductImageService images)
    {
        _queries = queries;
        _service = service;
        _images = images;
    }

    private static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

    [HttpGet("")]
    public async Task<IActionResult> Index(
        [FromQuery] string? search, [FromQuery] int page = 1, CancellationToken ct = default)
    {
        search = search?.Trim();
        if (search is { Length: > 100 }) search = search[..100];

        var result = await _queries.SearchProductsAsync(search, page, PageSize, ct);
        return View(new AdminProductListViewModel(result, search));
    }

    [HttpGet("new")]
    public async Task<IActionResult> Create(CancellationToken ct) =>
        View("Create", new ProductEditViewModel(new ProductForm(), await _queries.GetBrandsAsync(ct), null));

    [HttpPost("new")]
    public async Task<IActionResult> Create(
        [Bind(Prefix = "Form")] ProductForm form, CancellationToken ct)
    {
        ValidateEnums(form);

        if (ModelState.IsValid)
        {
            var result = await _service.CreateProductAsync(form.ToInput(), ct);
            if (result.Success)
            {
                TempData["AdminMessage"] = AdminMessages.Describe(result, IsArabic);
                return RedirectToAction(nameof(Edit), new { id = result.Id });
            }

            ModelState.AddModelError(string.Empty, AdminMessages.Describe(result, IsArabic));
        }

        return View("Create", new ProductEditViewModel(form, await _queries.GetBrandsAsync(ct), null));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var product = await _queries.GetProductAsync(id, ct);
        if (product is null) return NotFound();

        return View(new ProductEditViewModel(ProductForm.From(product), await _queries.GetBrandsAsync(ct), product));
    }

    [HttpPost("{id:guid}")]
    public async Task<IActionResult> Edit(
        Guid id, [Bind(Prefix = "Form")] ProductForm form, CancellationToken ct)
    {
        var product = await _queries.GetProductAsync(id, ct);
        if (product is null) return NotFound();

        ValidateEnums(form);

        if (ModelState.IsValid)
        {
            var result = await _service.UpdateProductAsync(id, form.ToInput(), ct);
            if (result.Success)
            {
                TempData["AdminMessage"] = AdminMessages.Describe(result, IsArabic);
                return RedirectToAction(nameof(Edit), new { id });
            }

            ModelState.AddModelError(string.Empty, AdminMessages.Describe(result, IsArabic));
        }

        return View(new ProductEditViewModel(form, await _queries.GetBrandsAsync(ct), product));
    }

    [HttpPost("{id:guid}/publish")]
    public async Task<IActionResult> SetPublished(Guid id, [FromForm] bool publish, CancellationToken ct)
    {
        Flash(await _service.SetPublishedAsync(id, publish, ct));
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:guid}/variants")]
    public async Task<IActionResult> AddVariant(
        Guid id, [FromForm] int sizeMl, [FromForm] string? price, [FromForm] int stock, CancellationToken ct)
    {
        if (!TryParsePrice(price, out var parsed))
            TempData["AdminError"] = IsArabic ? "السعر غير صحيح." : "Invalid price.";
        else
            Flash(await _service.AddVariantAsync(id, sizeMl, parsed, stock, ct));

        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:guid}/variants/{variantId:guid}/update")]
    public async Task<IActionResult> UpdateVariant(
        Guid id, Guid variantId, [FromForm] string? price, [FromForm] int stock, CancellationToken ct)
    {
        if (!TryParsePrice(price, out var parsed))
            TempData["AdminError"] = IsArabic ? "السعر غير صحيح." : "Invalid price.";
        else
            Flash(await _service.UpdateVariantAsync(id, variantId, parsed, stock, ct));

        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:guid}/variants/{variantId:guid}/delete")]
    public async Task<IActionResult> DeleteVariant(Guid id, Guid variantId, CancellationToken ct)
    {
        Flash(await _service.RemoveVariantAsync(id, variantId, ct));
        return RedirectToAction(nameof(Edit), new { id });
    }

    // ---------- Images ----------

    [HttpPost("{id:guid}/images")]
    [RequestSizeLimit(100_000_000)]
    [RequestFormLimits(MultipartBodyLengthLimit = 100_000_000)]
    public async Task<IActionResult> UploadImages(Guid id, List<IFormFile> files, CancellationToken ct)
    {
        var items = files
            .Select(f => new ImageUploadItem(f.FileName, f.Length, f.OpenReadStream))
            .ToList();

        Flash(await _images.AddAsync(id, items, ct));
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:guid}/images/{imageId:guid}/delete")]
    public async Task<IActionResult> DeleteImage(Guid id, Guid imageId, CancellationToken ct)
    {
        Flash(await _images.RemoveAsync(id, imageId, ct));
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:guid}/images/{imageId:guid}/move")]
    public async Task<IActionResult> MoveImage(Guid id, Guid imageId, [FromForm] int delta, CancellationToken ct)
    {
        Flash(await _images.MoveAsync(id, imageId, delta, ct));
        return RedirectToAction(nameof(Edit), new { id });
    }

    [HttpPost("{id:guid}/spin")]
    public async Task<IActionResult> SetSpin(Guid id, [FromForm] bool enabled, CancellationToken ct)
    {
        Flash(await _images.SetSpinAsync(id, enabled, ct));
        return RedirectToAction(nameof(Edit), new { id });
    }

    private void ValidateEnums(ProductForm form)
    {
        if (form.BrandId == Guid.Empty)
            ModelState.AddModelError("Form.BrandId", IsArabic ? "اختر الماركة." : "Select a brand.");

        if (!Enum.IsDefined(form.Gender))
            ModelState.AddModelError("Form.Gender", IsArabic ? "قيمة غير صحيحة." : "Invalid value.");

        if (!Enum.IsDefined(form.Concentration))
            ModelState.AddModelError("Form.Concentration", IsArabic ? "قيمة غير صحيحة." : "Invalid value.");
    }

    private void Flash(CatalogResult result)
    {
        var text = AdminMessages.Describe(result, IsArabic);
        if (result.Success) TempData["AdminMessage"] = text; else TempData["AdminError"] = text;
    }

    // Parsed with the invariant culture so Arabic UI culture never changes how "1450.50" is read.
    private static bool TryParsePrice(string? raw, out decimal price)
    {
        if (decimal.TryParse(raw?.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var value) && value > 0)
        {
            price = Math.Round(value, 2);
            return true;
        }

        price = 0;
        return false;
    }
}
