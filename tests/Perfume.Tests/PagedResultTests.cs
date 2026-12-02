using Xunit;
using Perfume.Application.Catalog;

namespace Perfume.Tests;

public class PagedResultTests
{
    [Fact]
    public void PagedResult_Calculates_TotalPages_Correctly()
    {
        // Arrange
        var items = new List<string> { "item1", "item2" };
        var totalCount = 20;
        var pageSize = 5;

        // Act
        var result = new PagedResult<string>(items, 1, pageSize, totalCount);

        // Assert
        Assert.Equal(4, result.TotalPages);
    }

    [Fact]
    public void PagedResult_HasNext_Returns_True_When_Not_On_Last_Page()
    {
        // Arrange
        var items = new List<string> { "item1" };
        var totalCount = 10;
        var page = 1;
        var pageSize = 5;

        // Act
        var result = new PagedResult<string>(items, page, pageSize, totalCount);

        // Assert
        Assert.True(result.HasNext);
    }

    [Fact]
    public void PagedResult_HasNext_Returns_False_When_On_Last_Page()
    {
        // Arrange
        var items = new List<string> { "item1" };
        var totalCount = 10;
        var page = 2;
        var pageSize = 5;

        // Act
        var result = new PagedResult<string>(items, page, pageSize, totalCount);

        // Assert
        Assert.False(result.HasNext);
    }

    [Fact]
    public void PagedResult_HasPrevious_Returns_True_When_Not_On_First_Page()
    {
        // Arrange
        var items = new List<string> { "item1" };
        var totalCount = 10;
        var page = 2;
        var pageSize = 5;

        // Act
        var result = new PagedResult<string>(items, page, pageSize, totalCount);

        // Assert
        Assert.True(result.HasPrevious);
    }

    [Fact]
    public void PagedResult_Handles_Zero_PageSize()
    {
        // Arrange
        var items = new List<string>();
        var totalCount = 10;
        var page = 1;
        var pageSize = 0;

        // Act
        var result = new PagedResult<string>(items, page, pageSize, totalCount);

        // Assert
        Assert.Equal(0, result.TotalPages);
    }
}
