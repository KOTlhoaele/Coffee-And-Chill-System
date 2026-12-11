using CoffeeNChill.Functions.Models;

namespace CoffeeNChill.Functions.Dtos;

/// <summary>
/// Outgoing representation of a menu item.
///
/// Storage keys are renamed to business terms (PartitionKey -> Category,
/// RowKey -> Sku) and internal concurrency data (ETag) is not exposed.
/// </summary>
public class MenuItemResponseDto
{
    public string Category { get; set; } = string.Empty;
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public double Price { get; set; }
    public bool IsAvailable { get; set; }
    public DateTimeOffset? LastModified { get; set; }

    /// <summary>Maps a storage entity onto the public response shape.</summary>
    public static MenuItemResponseDto FromEntity(MenuItemEntity entity) => new()
    {
        Category = entity.PartitionKey,
        Sku = entity.RowKey,
        Name = entity.Name,
        Description = entity.Description,
        Price = entity.Price,
        IsAvailable = entity.IsAvailable,
        LastModified = entity.Timestamp
    };
}
