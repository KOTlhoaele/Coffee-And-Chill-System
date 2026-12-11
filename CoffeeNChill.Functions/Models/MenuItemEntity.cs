using Azure;
using Azure.Data.Tables;

namespace CoffeeNChill.Functions.Models;

/// <summary>
/// Represents a single CoffeeNChill menu item as it is stored in the
/// "MenuItems" Azure Table.
///
/// Table schema (as specified in the POE brief):
///   PartitionKey -> Category  (e.g. "Hot Drinks", "Cold Drinks", "Pastries")
///   RowKey       -> Item SKU  (e.g. "COF-001", "PAS-104")
///
/// Partitioning by category is deliberate: it lets the
/// GetMenuItemsByCategory function filter on PartitionKey, which Azure
/// Table Storage can serve without scanning the whole table.
/// </summary>
public class MenuItemEntity : ITableEntity
{
    /// <summary>Menu category. Doubles as the table's PartitionKey.</summary>
    public string PartitionKey { get; set; } = string.Empty;

    /// <summary>Unique item SKU. Doubles as the table's RowKey.</summary>
    public string RowKey { get; set; } = string.Empty;

    /// <summary>Display name of the item, e.g. "Espresso".</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Short menu description shown to customers.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>
    /// Item price. Stored as a double because Azure Table Storage has no
    /// native decimal type - the SDK would otherwise persist it as a string.
    /// </summary>
    public double Price { get; set; }

    /// <summary>Whether the item can currently be ordered.</summary>
    public bool IsAvailable { get; set; }

    // --- ITableEntity members, populated by the Azure SDK ---

    /// <summary>Set by Azure Table Storage when the entity is written.</summary>
    public DateTimeOffset? Timestamp { get; set; }

    /// <summary>Concurrency token managed by Azure Table Storage.</summary>
    public ETag ETag { get; set; }
}
