using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Perfume.Application.Catalog;
using Perfume.Web.Features.Catalog.Models;

namespace Perfume.Web.Features.Catalog;

[Route("catalog")]
[AllowAnonymous]
public sealed class CatalogController : Controller
{
    private readonly IPerfumeQueries _queries;

    public CatalogController(IPerfumeQueries queries) => _queries = queries;

    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] CatalogQuery query, CancellationToken ct)
    {
        var result = await _queries.SearchAsync(query, ct);
        var brands = await _queries.GetBrandsAsync(ct);

        return View(new CatalogIndexViewModel(query, result, brands));
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> Details(string slug, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(slug) || slug.Length > 150)
            return NotFound();

        var perfume = await _queries.GetBySlugAsync(slug, ct);
        return perfume is null ? NotFound() : View(perfume);
    }
}
