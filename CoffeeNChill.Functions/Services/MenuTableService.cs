using Azure;
using Azure.Data.Tables;
using CoffeeNChill.Functions.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Services;

/// <summary>
/// Azure Table Storage implementation of <see cref="IMenuTableService"/>.
///
/// Points at whatever the "StorageConnectionString" setting resolves to.
/// Locally that is "UseDevelopmentStorage=true", which targets the Azurite
/// container on ports 10000 (Blob), 10001 (Queue) and 10002 (Table).
/// </summary>
public class MenuTableService : IMenuTableService
{
    private readonly TableClient _tableClient;
    private readonly ILogger<MenuTableService> _logger;
    private bool _tableChecked;

    public MenuTableService(IConfiguration configuration, ILogger<MenuTableService> logger)
    {
        _logger = logger;

        var connectionString = configuration["StorageConnectionString"]
                               ?? configuration["AzureWebJobsStorage"]
                               ?? "UseDevelopmentStorage=true";

        var tableName = configuration["MenuTableName"] ?? "MenuItems";

        _tableClient = new TableClient(connectionString, tableName);
    }

    /// <summary>
    /// Creates the table on first use. Cheaper than calling
    /// CreateIfNotExists on every single request.
    /// </summary>
    private async Task EnsureTableExistsAsync(CancellationToken cancellationToken)
    {
        if (_tableChecked) return;

        await _tableClient.CreateIfNotExistsAsync(cancellationToken);
        _tableChecked = true;

        _logger.LogInformation("MenuItems table verified/created in Azurite.");
    }

    public async Task AddMenuItemAsync(MenuItemEntity entity, CancellationToken cancellationToken = default)
    {
        await EnsureTableExistsAsync(cancellationToken);

        // AddEntity throws a 409 RequestFailedException when the
        // PartitionKey/RowKey pair already exists. The function layer
        // catches that and converts it to a 409 Conflict response.
        await _tableClient.AddEntityAsync(entity, cancellationToken);

        _logger.LogInformation(
            "Inserted menu item {Sku} into category {Category}.",
            entity.RowKey, entity.PartitionKey);
    }

    public async Task<IReadOnlyList<MenuItemEntity>> GetAllMenuItemsAsync(CancellationToken cancellationToken = default)
    {
        await EnsureTableExistsAsync(cancellationToken);

        var items = new List<MenuItemEntity>();

        // QueryAsync with no filter returns every entity, paged automatically
        // by the SDK as we enumerate.
        await foreach (var entity in _tableClient.QueryAsync<MenuItemEntity>(cancellationToken: cancellationToken))
        {
            items.Add(entity);
        }

        _logger.LogInformation("Retrieved {Count} menu item(s) from storage.", items.Count);

        return items;
    }

    public async Task<MenuItemEntity?> GetMenuItemAsync(string category, string sku, CancellationToken cancellationToken = default)
    {
        await EnsureTableExistsAsync(cancellationToken);

        try
        {
            var response = await _tableClient.GetEntityAsync<MenuItemEntity>(category, sku, cancellationToken: cancellationToken);
            return response.Value;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Not an error condition - the caller decides what a miss means.
            return null;
        }
    }
}
