using OrdersApi.Models;

namespace OrdersApi.Repositories;

/// <summary>Provides access to orders.</summary>
public interface IOrderRepository
{
    /// <summary>Lists orders, optionally filtered by status and customer ID.</summary>
    IEnumerable<Order> GetAll(string? status, Guid? customerId);

    /// <summary>Returns the order with the given ID, or <c>null</c> if none exists.</summary>
    Order? GetById(Guid id);

    /// <summary>Stores a new order.</summary>
    Order Add(Order order);

    /// <summary>Updates the status of an existing order.</summary>
    void UpdateStatus(Guid id, OrderStatus newStatus);
}
