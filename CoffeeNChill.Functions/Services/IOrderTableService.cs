using CoffeeNChill.Functions.Models;

namespace CoffeeNChill.Functions.Services;

/// <summary>
/// Everything the order functions need from the Orders table.
///
/// Keeping the storage code behind an interface (same as IMenuTableService)
/// means the functions only deal with orders, not TableClient details.
/// </summary>
public interface IOrderTableService
{
    /// <summary>Gets one order by its date and ID, or null if it doesn't exist.</summary>
    Task<OrderEntity?> GetOrderAsync(string orderDate, string orderId, CancellationToken cancellationToken = default);

    /// <summary>Finds an order using only its ID (searches every date partition).</summary>
    Task<OrderEntity?> FindOrderByIdAsync(string orderId, CancellationToken cancellationToken = default);

    /// <summary>Returns every order in the table.</summary>
    Task<IReadOnlyList<OrderEntity>> GetAllOrdersAsync(CancellationToken cancellationToken = default);

    /// <summary>Inserts the order, or replaces it if the same date + ID already exists.</summary>
    Task UpsertOrderAsync(OrderEntity entity, CancellationToken cancellationToken = default);

    /// <summary>Changes only the Status (and LastUpdated) of an existing order.</summary>
    Task UpdateOrderStatusAsync(string orderDate, string orderId, string newStatus, CancellationToken cancellationToken = default);
}
