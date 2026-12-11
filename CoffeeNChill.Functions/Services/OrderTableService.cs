using Azure;
using Azure.Data.Tables;
using CoffeeNChill.Functions.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Services;

/// <summary>
/// Azure Table Storage implementation of <see cref="IOrderTableService"/>.
///
/// Set up the same way as MenuTableService: it reads "StorageConnectionString"
/// (falling back to AzureWebJobsStorage), so in Docker Compose it can be pointed
/// at the Azurite container just by changing an environment variable.
/// </summary>
public class OrderTableService : IOrderTableService
{
    private readonly TableClient _tableClient;
    private readonly ILogger<OrderTableService> _logger;
    private bool _tableChecked;

    public OrderTableService(IConfiguration configuration, ILogger<OrderTableService> logger)
    {
        _logger = logger;

        var connectionString = configuration["StorageConnectionString"]
                               ?? configuration["AzureWebJobsStorage"]
                               ?? "UseDevelopmentStorage=true";

        var tableName = configuration["OrdersTableName"] ?? "Orders";

        _tableClient = new TableClient(connectionString, tableName);
    }

    /// <summary>
    /// Creates the Orders table the first time it's needed, so nobody has to
    /// create it by hand in Azurite before running the app.
    /// </summary>
    private async Task EnsureTableExistsAsync(CancellationToken cancellationToken)
    {
        if (_tableChecked) return;

        await _tableClient.CreateIfNotExistsAsync(cancellationToken);
        _tableChecked = true;

        _logger.LogInformation("Orders table verified/created in Azurite.");
    }

    public async Task<OrderEntity?> GetOrderAsync(string orderDate, string orderId, CancellationToken cancellationToken = default)
    {
        await EnsureTableExistsAsync(cancellationToken);

        try
        {
            var response = await _tableClient.GetEntityAsync<OrderEntity>(orderDate, orderId, cancellationToken: cancellationToken);
            return response.Value;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Not an error - it just means this order hasn't been saved yet.
            return null;
        }
    }

    public async Task<OrderEntity?> FindOrderByIdAsync(string orderId, CancellationToken cancellationToken = default)
    {
        await EnsureTableExistsAsync(cancellationToken);

        // We only have the OrderId here (not the date), so this searches every
        // partition for a matching RowKey. Fine for a canteen-sized table.
        await foreach (var entity in _tableClient.QueryAsync<OrderEntity>(
                           e => e.RowKey == orderId,
                           cancellationToken: cancellationToken))
        {
            return entity;
        }

        return null;
    }

    public async Task<IReadOnlyList<OrderEntity>> GetAllOrdersAsync(CancellationToken cancellationToken = default)
    {
        await EnsureTableExistsAsync(cancellationToken);

        var orders = new List<OrderEntity>();

        await foreach (var entity in _tableClient.QueryAsync<OrderEntity>(cancellationToken: cancellationToken))
        {
            orders.Add(entity);
        }

        _logger.LogInformation("Retrieved {Count} order(s) from storage.", orders.Count);

        return orders;
    }

    public async Task UpsertOrderAsync(OrderEntity entity, CancellationToken cancellationToken = default)
    {
        await EnsureTableExistsAsync(cancellationToken);

        // Replace mode overwrites the whole row, so a retried message starts clean.
        await _tableClient.UpsertEntityAsync(entity, TableUpdateMode.Replace, cancellationToken);

        _logger.LogInformation(
            "Saved order {OrderId} in partition {OrderDate} with status {Status}.",
            entity.RowKey, entity.PartitionKey, entity.Status);
    }

    public async Task UpdateOrderStatusAsync(string orderDate, string orderId, string newStatus, CancellationToken cancellationToken = default)
    {
        await EnsureTableExistsAsync(cancellationToken);

        // Only send the two columns that change. Merge mode leaves every other
        // column (CustomerName, TotalPrice, etc.) exactly as it was.
        var statusUpdate = new TableEntity(orderDate, orderId)
        {
            { "Status", newStatus },
            { "LastUpdated", DateTimeOffset.UtcNow }
        };

        // ETag.All = "update it whatever version is stored". Only ProcessOrderQueue
        // changes the status in Part 2, so there's nothing to clash with yet.
        await _tableClient.UpdateEntityAsync(statusUpdate, ETag.All, TableUpdateMode.Merge, cancellationToken);
    }
}
