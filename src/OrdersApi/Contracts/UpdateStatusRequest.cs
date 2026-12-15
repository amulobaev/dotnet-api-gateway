namespace OrdersApi.Contracts;

/// <summary>Request to change the order status.</summary>
/// <param name="Status">Requested order status.</param>
public record UpdateStatusRequest(TargetOrderStatus Status);
