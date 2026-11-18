using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Perfume.Application.Catalog;
using Perfume.Web.Models;

namespace Perfume.Web.Controllers;

public class HomeController : Controller
{
    private readonly IPerfumeQueries _queries;

    public HomeController(IPerfumeQueries queries) => _queries = queries;

    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var latest = await _queries.SearchAsync(
            new CatalogQuery { Sort = CatalogSort.Newest, PageSize = 4 }, ct);

        var brands = await _queries.GetBrandsAsync(ct);

        return View(new HomeViewModel(latest.Items, brands));
    }

    public IActionResult Privacy() => View();

    /// <summary>Rendered by UseStatusCodePagesWithReExecute; the original status code is preserved.</summary>
    [HttpGet("status/{code:int}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Status(int code) => View(code);

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
