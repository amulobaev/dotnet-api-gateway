using Microsoft.AspNetCore.Mvc;
using ProductsApi.Contracts;
using ProductsApi.Models;
using ProductsApi.Repositories;

namespace ProductsApi.Controllers;

/// <summary>Manage products.</summary>
[ApiController]
[Route("api/products")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
[Tags("Products")]
public class ProductsController : ControllerBase
{
    private readonly IProductRepository _repository;

    /// <inheritdoc/>
    public ProductsController(IProductRepository repository)
    {
        _repository = repository;
    }

    /// <summary>List products</summary>
    /// <param name="categoryId">Filter by category ID.</param>
    /// <param name="inStock">Use true for in-stock products or false for out-of-stock products. Omit to include both.</param>
    /// <param name="search">Search the product name, description or SKU.</param>
    [HttpGet]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<IEnumerable<ProductSummaryDto>>(StatusCodes.Status200OK, "application/json")]
    public IActionResult GetProducts(
        [FromQuery] Guid? categoryId,
        [FromQuery] bool? inStock,
        [FromQuery] string? search)
    {
        var products = _repository.GetAll(categoryId, inStock, search);
        return Ok(products.Select(ToSummary));
    }

    /// <summary>Get a product by ID</summary>
    /// <param name="id">Product ID.</param>
    [HttpGet("{id:guid}")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public IActionResult GetProduct(Guid id)
    {
        var product = _repository.GetById(id);
        return product is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Product not found.")
            : Ok(ToDetail(product));
    }

    /// <summary>Create a product</summary>
    /// <param name="request">Details of the new product.</param>
    [HttpPost]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status201Created, "application/json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public IActionResult CreateProduct([FromBody] CreateProductRequest request)
    {
        var product = new Product
        {
            Name          = request.Name,
            Description   = request.Description,
            Price         = request.Price,
            StockQuantity = request.StockQuantity,
            CategoryId    = request.CategoryId,
            Sku           = request.Sku
        };

        _repository.Add(product);
        return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, ToDetail(product));
    }

    /// <summary>Update a product</summary>
    /// <param name="id">Product ID.</param>
    /// <param name="request">Fields to update. Null values leave existing fields unchanged.</param>
    [HttpPut("{id:guid}")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    public IActionResult UpdateProduct(Guid id, [FromBody] UpdateProductRequest request)
    {
        var product = _repository.Update(id, p =>
        {
            if (request.Name        is not null) p.Name        = request.Name;
            if (request.Description is not null) p.Description = request.Description;
            if (request.Price       is not null) p.Price       = request.Price.Value;
            if (request.CategoryId  is not null) p.CategoryId  = request.CategoryId.Value;
        });

        return product is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Product not found.")
            : Ok(ToDetail(product));
    }

    /// <summary>Set the stock quantity</summary>
    /// <param name="id">Product ID.</param>
    /// <param name="request">New total quantity in stock.</param>
    [HttpPut("{id:guid}/stock")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status415UnsupportedMediaType, "application/problem+json")]
    [ProducesResponseType<ProductDetailDto>(StatusCodes.Status200OK, "application/json")]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, "application/problem+json")]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, "application/problem+json")]
    public IActionResult UpdateStock(Guid id, [FromBody] UpdateStockRequest request)
    {
        var product = _repository.Update(id, p => p.StockQuantity = request.Quantity);
        return product is null
            ? Problem(statusCode: StatusCodes.Status404NotFound, title: "Product not found.")
            : Ok(ToDetail(product));
    }

    // ── helpers ────────────────────────────────────────────────────────────────

    private static ProductSummaryDto ToSummary(Product p) =>
        new(p.Id, p.Name, p.Price, p.StockQuantity, p.CategoryId);

    private static ProductDetailDto ToDetail(Product p) =>
        new(p.Id, p.Name, p.Price, p.StockQuantity, p.CategoryId,
            p.Description, p.Sku, p.CreatedAt, p.UpdatedAt);
}
