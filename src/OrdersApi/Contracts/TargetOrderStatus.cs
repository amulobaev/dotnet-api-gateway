namespace OrdersApi.Contracts;

/// <summary>Allowed target states. Only new orders can enter the Pending state.</summary>
public enum TargetOrderStatus
{
    /// <summary>Confirmed.</summary>
    Confirmed,
    /// <summary>Shipped.</summary>
    Shipped,
    /// <summary>Cancelled.</summary>
    Cancelled
}
