namespace OrdersApi.Models;

/// <summary>Order status.</summary>
public enum OrderStatus
{
    /// <summary>Awaiting confirmation.</summary>
    Pending,
    /// <summary>Confirmed.</summary>
    Confirmed,
    /// <summary>Shipped.</summary>
    Shipped,
    /// <summary>Cancelled.</summary>
    Cancelled
}
