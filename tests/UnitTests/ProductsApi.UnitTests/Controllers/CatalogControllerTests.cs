using Microsoft.AspNetCore.Mvc;
using ProductsApi.Contracts;
using ProductsApi.Controllers;
using ProductsApi.Models;
using ProductsApi.Repositories;
using Xunit;

namespace ProductsApi.UnitTests.Controllers;

public class CatalogControllerTests
{
    private readonly ProductRepository _repository = new();
    private readonly ProductsController _products;

    public CatalogControllerTests() => _products = new ProductsController(_repository);

    [Fact]
    public void CreateProduct_PersistsTheProductAndLinksToItsDetails()
    {
        var category = _repository.GetAllCategories().First();
        var request = new CreateProductRequest("Lamp", "Warm light", 29.95, 10, category.Id, "L-01");

        var created = Assert.IsType<CreatedAtActionResult>(_products.CreateProduct(request));
        var product = Assert.IsType<ProductDetailDto>(created.Value);

        Assert.Equal(nameof(ProductsController.GetProduct), created.ActionName);
        Assert.Equal(product.Id, created.RouteValues!["id"]);
        Assert.Equal(request.Sku, product.Sku);
        Assert.Equal(category.Id, product.CategoryId);
        Assert.Equal(product, Assert.IsType<OkObjectResult>(_products.GetProduct(product.Id)).Value);
    }

    [Fact]
    public void UpdateProduct_LeavesOmittedFieldsAndStockUnchanged()
    {
        var product = _repository.Add(new Product
        {
            Name = "Lamp", Description = "Warm light", CategoryId = Guid.NewGuid(), Price = 30, StockQuantity = 4
        });
        var originalCategory = product.CategoryId;

        var result = _products.UpdateProduct(product.Id, new UpdateProductRequest("Desk lamp", null, 0, null));

        var updated = Assert.IsType<ProductDetailDto>(Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal("Desk lamp", updated.Name);
        Assert.Equal(0, updated.Price);
        Assert.Equal("Warm light", updated.Description);
        Assert.Equal(originalCategory, updated.CategoryId);
        Assert.Equal(4, updated.StockQuantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void UpdateStock_SetsAnAbsoluteQuantity(int quantity)
    {
        var product = _repository.Add(new Product { Name = "Lamp", StockQuantity = 3 });

        var result = _products.UpdateStock(product.Id, new UpdateStockRequest { Quantity = quantity });

        var updated = Assert.IsType<ProductDetailDto>(Assert.IsType<OkObjectResult>(result).Value);
        Assert.Equal(quantity, updated.StockQuantity);
        Assert.Equal(quantity, _repository.GetById(product.Id)!.StockQuantity);
    }

    [Fact]
    public void MissingProduct_ReturnsNotFoundForLookupsAndBothUpdates()
    {
        var id = Guid.NewGuid();
        IActionResult[] results =
        [
            _products.GetProduct(id),
            _products.UpdateProduct(id, new UpdateProductRequest("Lamp", null, null, null)),
            _products.UpdateStock(id, new UpdateStockRequest { Quantity = 1 })
        ];

        Assert.All(results, result =>
        {
            var response = Assert.IsType<ObjectResult>(result);
            Assert.Equal(404, response.StatusCode);
            Assert.Equal(404, Assert.IsType<ProblemDetails>(response.Value).Status);
        });
    }

    [Fact]
    public void Categories_IncludeEverySeededProductCategoryInNameOrder()
    {
        var controller = new CategoriesController(_repository);

        var result = Assert.IsType<OkObjectResult>(controller.GetCategories());
        var categories = Assert.IsAssignableFrom<IEnumerable<CategoryDto>>(result.Value).ToList();

        Assert.Equal(["Accessories", "Electronics"], categories.Select(category => category.Name));
        Assert.All(_repository.GetAll(null, null, null),
            product => Assert.Contains(categories, category => category.Id == product.CategoryId));
    }
}
