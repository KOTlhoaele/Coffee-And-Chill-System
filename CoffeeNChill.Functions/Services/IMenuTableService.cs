using CoffeeNChill.Functions.Models;

namespace CoffeeNChill.Functions.Services;

/// <summary>
/// Abstraction over the "MenuItems" Azure Table.
///
/// The functions depend on this interface rather than on TableClient
/// directly, which keeps Azure SDK code out of the HTTP layer and makes
/// the functions testable.
/// </summary>
public interface IMenuTableService
{
    /// <summary>Inserts a new menu item. Throws if the SKU already exists in that category.</summary>
    Task AddMenuItemAsync(MenuItemEntity entity, CancellationToken cancellationToken = default);

    /// <summary>Returns every menu item in the table.</summary>
    Task<IReadOnlyList<MenuItemEntity>> GetAllMenuItemsAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns a single item, or null when it does not exist.</summary>
    Task<MenuItemEntity?> GetMenuItemAsync(string category, string sku, CancellationToken cancellationToken = default);
}
