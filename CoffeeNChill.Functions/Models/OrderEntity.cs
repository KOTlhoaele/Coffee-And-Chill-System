using Azure;
using Azure.Data.Tables;

namespace CoffeeNChill.Functions.Models;

/// <summary>
/// A single order as it is stored in the "Orders" Azure Table.
///
/// Table schema (as specified in the POE brief):
///   PartitionKey -> OrderDate (e.g. "2026-10-12", taken from OrderTimestamp)
///   RowKey       -> OrderId   (e.g. "ORD-2026-8801")
///   Status       -> "Received", "Preparing", "Ready" or "Collected"
///
/// Partitioning by date keeps each day's orders together, so staff could
/// pull up "today's orders" without scanning the whole table.
/// </summary>
public class OrderEntity : ITableEntity
{
    /// <summary>Order date in yyyy-MM-dd format. Doubles as the PartitionKey.</summary>
    public string PartitionKey { get; set; } = string.Empty;

    /// <summary>Unique order number. Doubles as the RowKey.</summary>
    public string RowKey { get; set; } = string.Empty;

    /// <summary>Name of the student who placed the order.</summary>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>
    /// Item SKUs as one comma-separated string, e.g. "COF-001,PAS-104".
    /// Azure Tables can't store a list directly, so the list gets joined
    /// before saving and split again when it is read back.
    /// </summary>
    public string SelectedItemSKUs { get; set; } = string.Empty;

    /// <summary>Total order price in ZAR. A double for the same reason as MenuItemEntity.Price.</summary>
    public double TotalPrice { get; set; }

    /// <summary>When the student placed the order (UTC).</summary>
    public DateTimeOffset OrderTimestamp { get; set; }

    /// <summary>Where the order is in the barista lifecycle. See <see cref="OrderStatus"/>.</summary>
    public string Status { get; set; } = OrderStatus.Received;

    /// <summary>When the status last changed (UTC).</summary>
    public DateTimeOffset LastUpdated { get; set; }

    // --- ITableEntity members, populated by the Azure SDK ---

    /// <summary>Set by Azure Table Storage when the entity is written.</summary>
    public DateTimeOffset? Timestamp { get; set; }

    /// <summary>Concurrency token managed by Azure Table Storage.</summary>
    public ETag ETag { get; set; }
}
