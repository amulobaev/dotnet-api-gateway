using Microsoft.AspNetCore.Mvc;
using ProductsApi.Contracts;
using ProductsApi.Repositories;

namespace ProductsApi.Controllers;

/// <summary>Manage product categories.</summary>
[ApiController]
[Route("api/categories")]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status500InternalServerError, "application/problem+json")]
[Tags("Categories")]
public class CategoriesController : ControllerBase
{
    private readonly IProductRepository _repository;

    /// <inheritdoc/>
    public CategoriesController(IProductRepository repository)
    {
        _repository = repository;
    }

    /// <summary>List all categories</summary>
    [HttpGet]
    [ProducesResponseType<IEnumerable<CategoryDto>>(StatusCodes.Status200OK, "application/json")]
    public IActionResult GetCategories()
    {
        var categories = _repository.GetAllCategories();
        return Ok(categories.Select(c => new CategoryDto(c.Id, c.Name)));
    }
}
