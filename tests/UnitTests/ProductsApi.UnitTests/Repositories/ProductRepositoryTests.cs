using ProductsApi.Models;
using ProductsApi.Repositories;
using Xunit;

namespace ProductsApi.UnitTests.Repositories;

public class ProductRepositoryTests
{
    private readonly ProductRepository _repository = new();

    [Theory]
    [InlineData("dEsK lAmP")]
    [InlineData("Dimmable")]
    [InlineData("lamp-42")]
    public void Search_MatchesNameDescriptionOrSkuIgnoringCase(string search)
    {
        var lamp = _repository.Add(new Product
        {
            Name = "Desk Lamp",
            Description = "A dimmable work light",
            Sku = "LAMP-42"
        });
        _repository.Add(new Product { Name = "Notebook" });

        var result = Assert.Single(_repository.GetAll(null, null, search));

        Assert.Equal(lamp.Id, result.Id);
    }

    [Fact]
    public void GetAll_AppliesCategoryStockAndSearchTogether()
    {
        var category = Guid.NewGuid();
        var match = _repository.Add(new Product { Name = "Lamp", CategoryId = category, StockQuantity = 1 });
        _repository.Add(new Product { Name = "Lamp", CategoryId = category, StockQuantity = 0 });
        _repository.Add(new Product { Name = "Lamp", CategoryId = Guid.NewGuid(), StockQuantity = 1 });
        _repository.Add(new Product { Name = "Desk", CategoryId = category, StockQuantity = 1 });

        var result = Assert.Single(_repository.GetAll(category, true, "lamp"));

        Assert.Equal(match.Id, result.Id);
    }

    [Fact]
    public void GetAll_WhitespaceSearchKeepsOutOfStockProductsSortedByName()
    {
        var category = Guid.NewGuid();
        _repository.Add(new Product { Name = "Red", CategoryId = category });
        _repository.Add(new Product { Name = "Green", CategoryId = category, StockQuantity = 2 });
        _repository.Add(new Product { Name = "Blue", CategoryId = category });

        var names = _repository.GetAll(category, false, "  ").Select(product => product.Name);

        Assert.Equal(["Blue", "Red"], names);
    }

    [Fact]
    public void Update_ChangesOnlyTheRequestedProductAndRefreshesItsTimestamp()
    {
        var product = _repository.Add(new Product { Name = "Lamp", UpdatedAt = DateTimeOffset.UnixEpoch });
        var other = _repository.Add(new Product { Name = "Desk", Price = 100 });

        _repository.Update(product.Id, item => item.Price = 20);

        var stored = _repository.GetById(product.Id);
        Assert.NotNull(stored);
        Assert.Equal(20, stored.Price);
        Assert.True(stored.UpdatedAt > DateTimeOffset.UnixEpoch);
        Assert.Equal(100, _repository.GetById(other.Id)!.Price);
    }

    [Fact]
    public void Update_UnknownIdSkipsTheCallback()
    {
        var result = _repository.Update(Guid.NewGuid(), _ => Assert.Fail("Unexpected product update."));

        Assert.Null(result);
    }
}
