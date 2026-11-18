using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Perfume.Application.Catalog;
using Perfume.Web.Features.AdminBrands.Models;
using Perfume.Web.Features.Shared;

namespace Perfume.Web.Features.AdminBrands;

[Route("admin/brands")]
[Authorize(Policy = "AdminOnly")]
public sealed class AdminBrandsController : Controller
{
    private readonly IAdminCatalogQueries _queries;
    private readonly CatalogManagementService _service;

    public AdminBrandsController(IAdminCatalogQueries queries, CatalogManagementService service)
    {
        _queries = queries;
        _service = service;
    }

    private static bool IsArabic => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ar";

    [HttpGet("")]
    public async Task<IActionResult> Index(CancellationToken ct) =>
        View(new BrandsViewModel(await _queries.GetBrandsAsync(ct), new BrandForm()));

    [HttpPost("")]
    public async Task<IActionResult> Index(
        [Bind(Prefix = "Form")] BrandForm form, CancellationToken ct)
    {
        if (ModelState.IsValid)
        {
            var result = await _service.CreateBrandAsync(form.ToInput(), ct);
            if (result.Success)
            {
                TempData["AdminMessage"] = AdminMessages.Describe(result, IsArabic);
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, AdminMessages.Describe(result, IsArabic));
        }

        return View(new BrandsViewModel(await _queries.GetBrandsAsync(ct), form));
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var brand = await _queries.GetBrandAsync(id, ct);
        if (brand is null) return NotFound();

        var form = new BrandForm { NameAr = brand.NameAr, NameEn = brand.NameEn, Slug = brand.Slug };
        return View(new BrandEditViewModel(brand, form));
    }

    [HttpPost("{id:guid}")]
    public async Task<IActionResult> Edit(
        Guid id, [Bind(Prefix = "Form")] BrandForm form, CancellationToken ct)
    {
        var brand = await _queries.GetBrandAsync(id, ct);
        if (brand is null) return NotFound();

        if (ModelState.IsValid)
        {
            var result = await _service.UpdateBrandAsync(id, form.ToInput(), ct);
            if (result.Success)
            {
                TempData["AdminMessage"] = AdminMessages.Describe(result, IsArabic);
                return RedirectToAction(nameof(Index));
            }

            ModelState.AddModelError(string.Empty, AdminMessages.Describe(result, IsArabic));
        }

        return View(new BrandEditViewModel(brand, form));
    }
}
