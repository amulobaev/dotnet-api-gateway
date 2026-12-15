using ProductsApi.Models;

namespace ProductsApi.Repositories;

/// <summary>Provides access to products and categories.</summary>
public interface IProductRepository
{
    /// <summary>Lists products that match the specified filters.</summary>
    IEnumerable<Product> GetAll(Guid? categoryId, bool? inStock, string? search);

    /// <summary>Finds a product by ID.</summary>
    Product? GetById(Guid id);

    /// <summary>Adds a product to the catalog.</summary>
    Product Add(Product product);

    /// <summary>Updates the specified product fields.</summary>
    Product? Update(Guid id, Action<Product> applyChanges);

    /// <summary>Lists all product categories.</summary>
    IEnumerable<Category> GetAllCategories();
}
