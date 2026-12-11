using CoffeeNChill.Functions.Models;

namespace CoffeeNChill.Functions.Dtos;

/// <summary>
/// What the GET /api/orders endpoints send back.
///
/// Same idea as MenuItemResponseDto: the client gets normal property names
/// (OrderId, OrderDate) instead of RowKey/PartitionKey, and the SKUs come
/// back as a proper list instead of the comma-separated string we store.
/// </summary>
public class OrderResponseDto
{
    /// <summary>Unique order number (the RowKey).</summary>
    public string OrderId { get; set; } = string.Empty;

    /// <summary>Order date in yyyy-MM-dd format (the PartitionKey).</summary>
    public string OrderDate { get; set; } = string.Empty;

    /// <summary>Name of the student who placed the order.</summary>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>SKUs of the items in the order.</summary>
    public List<string> SelectedItemSKUs { get; set; } = new();

    /// <summary>Total order price in ZAR.</summary>
    public double TotalPrice { get; set; }

    /// <summary>When the order was placed (UTC).</summary>
    public DateTimeOffset OrderTimestamp { get; set; }

    /// <summary>Current status: Received, Preparing, Ready or Collected.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>When the status last changed (UTC).</summary>
    public DateTimeOffset LastUpdated { get; set; }

    /// <summary>Maps a stored OrderEntity onto the response shape.</summary>
    public static OrderResponseDto FromEntity(OrderEntity entity) => new()
    {
        OrderId = entity.RowKey,
        OrderDate = entity.PartitionKey,
        CustomerName = entity.CustomerName,
        SelectedItemSKUs = entity.SelectedItemSKUs
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList(),
        TotalPrice = entity.TotalPrice,
        OrderTimestamp = entity.OrderTimestamp,
        Status = entity.Status,
        LastUpdated = entity.LastUpdated
    };
}
