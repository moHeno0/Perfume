using Microsoft.EntityFrameworkCore;
using Microsoft.Data.Sqlite;
using Perfume.Application.Catalog;
using Perfume.Infrastructure.Persistence;
using Perfume.Infrastructure.Persistence.Queries;
using Perfume.Domain.Entities;
using Perfume.Domain.ValueObjects;
using Perfume.Domain.Enums;
using Xunit;

namespace Perfume.Tests;

public class PerfumeQueriesTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly PerfumeQueries _queries;
    private readonly SqliteConnection _connection;

    public PerfumeQueriesTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        _queries = new PerfumeQueries(_db);
        SeedData();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
        GC.SuppressFinalize(this);
    }

    private void SeedData()
    {
        var brand1 = new Brand(new LocalizedText("ماركة١", "Brand1"), "brand1");
        var brand2 = new Brand(new LocalizedText("ماركة٢", "Brand2"), "brand2");
        _db.Brands.AddRange(brand1, brand2);

        for (int i = 0; i < 20; i++)
        {
            var perfume = new PerfumeProduct(
                new LocalizedText($"عطر{i}", $"Perfume{i}"),
                new LocalizedText($"وصف{i}", $"Description{i}"),
                $"perfume{i}",
                i % 2 == 0 ? brand1.Id : brand2.Id,
                i % 2 == 0 ? Gender.Men : Gender.Women,
                Concentration.EauDeParfum
            );
            perfume.AddVariant(100, new Money(100, "SAR"), 10);
            perfume.Publish();
            _db.Perfumes.Add(perfume);
        }
        _db.SaveChanges();
    }

    [Fact]
    public async Task SearchAsync_ReturnsFirstPage()
    {
        var query = new CatalogQuery { Page = 1, PageSize = 5 };
        var result = await _queries.SearchAsync(query);
        Assert.Equal(5, result.Items.Count);
        Assert.Equal(1, result.Page);
    }

    [Fact]
    public async Task SearchAsync_ReturnsLastPage()
    {
        var totalCount = _db.Perfumes.Count();
        var pageSize = 5;
        var lastPage = (int)Math.Ceiling((double)totalCount / pageSize);
        var query = new CatalogQuery { Page = lastPage, PageSize = pageSize };
        var result = await _queries.SearchAsync(query);
        Assert.True(result.Items.Count <= pageSize);
        Assert.Equal(lastPage, result.Page);
    }

    [Fact]
    public async Task SearchAsync_HandlesEmptyResult()
    {
        // Add a brand but no perfumes for it? No, query is based on all active perfumes.
        // Let's deactivate all perfumes.
        var perfumes = await _db.Perfumes.ToListAsync();
        foreach (var p in perfumes) p.Unpublish();
        await _db.SaveChangesAsync();

        var query = new CatalogQuery { Page = 1, PageSize = 5 };
        var result = await _queries.SearchAsync(query);
        Assert.Empty(result.Items);
    }

    [Fact]
    public async Task SearchAsync_HandlesLargePageSize()
    {
        var query = new CatalogQuery { Page = 1, PageSize = 1000 };
        var result = await _queries.SearchAsync(query);
        // Should be clamped to MaxPageSize = 48
        Assert.True(result.Items.Count <= 48);
    }

    [Fact]
    public async Task SearchAsync_HandlesInvalidPageNumber()
    {
        var query = new CatalogQuery { Page = 0, PageSize = 5 };
        var result = await _queries.SearchAsync(query);
        Assert.Equal(1, result.Page); // Should default to 1
    }

    [Fact]
    public async Task SearchAsync_MaintainsOrdering()
    {
        // Test ordering by name (not implemented in PerfumeQueries as CatalogSort.Name, let's see...)
        // Actually, CatalogSort.Name is implemented.
        var query = new CatalogQuery { Page = 1, PageSize = 20, Sort = CatalogSort.Name };
        var result = await _queries.SearchAsync(query);

        var names = result.Items.Select(i => i.NameEn).ToList();
        var sortedNames = names.OrderBy(n => n).ToList();
        Assert.Equal(sortedNames, names);
    }
}
