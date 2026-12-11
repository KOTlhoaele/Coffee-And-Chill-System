using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Functions.Dtos;

/// <summary>
/// Incoming JSON body for POST /api/menu.
///
/// This is deliberately a separate type from <see cref="Models.MenuItemEntity"/>.
/// Callers should not have to know about Azure Table concepts such as
/// PartitionKey, RowKey or ETag - they send Category and Sku, and the
/// service layer maps those onto the storage keys.
/// </summary>
public class CreateMenuItemDto
{
    /// <summary>Menu category, e.g. "Hot Drinks". Becomes the PartitionKey.</summary>
    [Required(ErrorMessage = "Category is required.")]
    [StringLength(64, MinimumLength = 1, ErrorMessage = "Category must be between 1 and 64 characters.")]
    [RegularExpression(@"^[^/\\#?]+$", ErrorMessage = "Category may not contain the characters / \\ # or ?")]
    public string? Category { get; set; }

    /// <summary>Unique item SKU, e.g. "COF-001". Becomes the RowKey.</summary>
    [Required(ErrorMessage = "Sku is required.")]
    [StringLength(32, MinimumLength = 1, ErrorMessage = "Sku must be between 1 and 32 characters.")]
    [RegularExpression(@"^[^/\\#?]+$", ErrorMessage = "Sku may not contain the characters / \\ # or ?")]
    public string? Sku { get; set; }

    /// <summary>Item name, e.g. "Espresso".</summary>
    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100, MinimumLength = 1, ErrorMessage = "Name must be between 1 and 100 characters.")]
    public string? Name { get; set; }

    /// <summary>Short menu description. Optional.</summary>
    [StringLength(500, ErrorMessage = "Description may not exceed 500 characters.")]
    public string? Description { get; set; }

    /// <summary>Item price in ZAR. Must be greater than zero.</summary>
    [Range(0.01, 100000, ErrorMessage = "Price must be greater than 0.")]
    public double Price { get; set; }

    /// <summary>Availability status. Defaults to true when omitted.</summary>
    public bool IsAvailable { get; set; } = true;
}
