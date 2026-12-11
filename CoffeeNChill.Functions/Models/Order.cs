using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Functions.Models;

/// <summary>
/// An order that comes through on the order-processing-queue.
///
/// The queue producer (POST /api/orders/queue) turns a student's order into
/// JSON and puts it on the queue. ProcessOrderQueue then reads that JSON
/// back into this Order object before saving it to the Orders table.
///
/// Example message (from the POE brief):
/// {
///   "OrderId": "ORD-2026-8801",
///   "CustomerName": "Jane Smith",
///   "SelectedItemSKUs": ["COF-001", "PAS-104"],
///   "TotalPrice": 65.00,
///   "OrderTimestamp": "2026-10-12T10:15:00Z"
/// }
///
/// The length limits match QueueOrderRequest (the producer's DTO), so any order
/// the producer accepts won't get rejected here later.
/// </summary>
public class Order
{
    /// <summary>
    /// Unique order number, e.g. "ORD-2026-8801". Becomes the RowKey in the Orders table,
    /// so it uses the same character rule as Sku in CreateMenuItemDto
    /// (Azure Tables doesn't allow / \ # or ? in a key).
    /// </summary>
    [Required(ErrorMessage = "OrderId is required.")]
    [StringLength(64, MinimumLength = 5, ErrorMessage = "OrderId must be between 5 and 64 characters.")]
    [RegularExpression(@"^[^/\\#?]+$", ErrorMessage = "OrderId may not contain the characters / \\ # or ?")]
    public string? OrderId { get; set; }

    /// <summary>Name of the student who placed the order.</summary>
    [Required(ErrorMessage = "CustomerName is required.")]
    [StringLength(120, MinimumLength = 1, ErrorMessage = "CustomerName must be between 1 and 120 characters.")]
    public string? CustomerName { get; set; }

    /// <summary>SKUs of the menu items in the order, e.g. ["COF-001", "PAS-104"].</summary>
    [Required(ErrorMessage = "SelectedItemSKUs is required.")]
    [MinLength(1, ErrorMessage = "An order needs at least one item SKU.")]
    public List<string>? SelectedItemSKUs { get; set; }

    /// <summary>Total cost of the order in ZAR. Has to be more than zero.</summary>
    [Range(0.01, 100000, ErrorMessage = "TotalPrice must be greater than 0.")]
    public double TotalPrice { get; set; }

    /// <summary>
    /// When the order was placed (UTC). The date part of this becomes the
    /// PartitionKey (OrderDate) in the Orders table.
    /// </summary>
    [Required(ErrorMessage = "OrderTimestamp is required.")]
    public DateTimeOffset? OrderTimestamp { get; set; }
}