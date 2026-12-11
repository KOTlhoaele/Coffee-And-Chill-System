using System.Globalization;
using System.Text.Json;
using Azure;
using CoffeeNChill.Functions.Models;
using CoffeeNChill.Functions.Services;
using CoffeeNChill.Functions.Validation;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Functions;

// References:
//   Microsoft (n.d.) Azure Queue storage trigger and bindings for Azure Functions overview. Microsoft Learn.
//     Available at: https://learn.microsoft.com/azure/azure-functions/functions-bindings-storage-queue
//     (Accessed: 7 October 2026).
//   Anthropic (2026) Claude [Large language model]. Used to help plan and write this function.
//     Available at: https://claude.ai (Accessed: 7 October 2026).

/// <summary>
/// Queue-triggered functions for the CoffeeNChill peak-hour order workflow.
///
///   ProcessOrderQueue        -> runs automatically when an order lands on order-processing-queue
///   ProcessOrderQueuePoison  -> runs when an order has failed every retry and the Functions
///                               runtime has moved it to order-processing-queue-poison
///
/// The retry settings (maxDequeueCount, visibilityTimeout, polling speed) are in host.json.
/// </summary>
public class ProcessOrderQueue
{
    private readonly IOrderTableService _orderTableService;
    private readonly ILogger<ProcessOrderQueue> _logger;
    private readonly TimeSpan _statusStepDelay;

    /// <summary>Case-insensitive, same as MenuFunctions, so "orderId" and "OrderId" both work.</summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public ProcessOrderQueue(
        IOrderTableService orderTableService,
        IConfiguration configuration,
        ILogger<ProcessOrderQueue> logger)
    {
        _orderTableService = orderTableService;
        _logger = logger;

        // Gap between each status change. Defaults to 5 seconds so the change is slow
        // enough to watch in Postman, but it can be changed with "OrderStatusStepDelaySeconds".
        var delaySeconds = int.TryParse(configuration["OrderStatusStepDelaySeconds"], out var parsed) && parsed >= 0
            ? parsed
            : 5;

        _statusStepDelay = TimeSpan.FromSeconds(delaySeconds);
    }

    /// <summary>
    /// Takes an order off order-processing-queue, logs it in the Orders table and
    /// moves it through the barista lifecycle.
    /// </summary>
    /// <remarks>
    /// Workflow (from the POE brief):
    ///   1. Triggers automatically when a message arrives on order-processing-queue.
    ///   2. Parses the JSON payload into an Order object.
    ///   3. Writes the order to the Orders table (PartitionKey = OrderDate, RowKey = OrderId, Status = "Received").
    ///   4. Moves the status along: Received -> Preparing -> Ready -> Collected.
    ///
    /// If anything throws, the runtime puts the message back on the queue and tries again.
    /// After maxDequeueCount failed attempts it gets moved to the poison queue.
    /// </remarks>
    [Function("ProcessOrderQueue")]
    public async Task Run(
        [QueueTrigger("order-processing-queue")] string message,
        FunctionContext context,
        CancellationToken cancellationToken)
    {
        // --- 1. Triggered: the runtime calls this as soon as a message arrives ---
        var messageId = GetBindingValue(context, "Id");
        var dequeueCount = GetBindingValue(context, "DequeueCount");

        _logger.LogInformation(
            "ProcessOrderQueue triggered for message {MessageId} (attempt {DequeueCount}).",
            messageId, dequeueCount);

        // --- 2. Parse the JSON payload into an Order object (throws if it's invalid) ---
        var order = ParseOrder(message, messageId);

        var orderId = order.OrderId!.Trim();
        var orderTimestamp = order.OrderTimestamp!.Value;
        var orderDate = orderTimestamp.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        try
        {
            // If this order already made it all the way to "Collected", this message is a
            // duplicate, so we skip it instead of making the barista do it twice.
            var existing = await _orderTableService.GetOrderAsync(orderDate, orderId, cancellationToken);

            if (existing is not null && existing.Status == OrderStatus.Collected)
            {
                _logger.LogWarning(
                    "Order {OrderId} was already collected. Skipping duplicate message {MessageId}.",
                    orderId, messageId);
                return;
            }

            // --- 3. Write the order to the Orders table with Status "Received" ---
            var entity = new OrderEntity
            {
                PartitionKey = orderDate,
                RowKey = orderId,
                CustomerName = order.CustomerName!.Trim(),
                SelectedItemSKUs = string.Join(",", order.SelectedItemSKUs!.Select(sku => sku.Trim())),
                TotalPrice = order.TotalPrice,
                OrderTimestamp = orderTimestamp,
                Status = OrderStatus.Received,
                LastUpdated = DateTimeOffset.UtcNow
            };

            // Upsert instead of insert: if an earlier attempt crashed halfway through,
            // the retry just resets the order to "Received" and carries on from there.
            await _orderTableService.UpsertOrderAsync(entity, cancellationToken);

            _logger.LogInformation(
                "Order {OrderId} for {CustomerName} logged in the Orders table (partition {OrderDate}) as {Status}.",
                orderId, entity.CustomerName, orderDate, OrderStatus.Received);

            // --- 4. Simulate the barista lifecycle: Received -> Preparing -> Ready -> Collected ---
            foreach (var nextStatus in OrderStatus.Lifecycle.Skip(1))
            {
                await Task.Delay(_statusStepDelay, cancellationToken);

                await _orderTableService.UpdateOrderStatusAsync(orderDate, orderId, nextStatus, cancellationToken);

                _logger.LogInformation("Order {OrderId} status changed to {Status}.", orderId, nextStatus);
            }

            _logger.LogInformation("Order {OrderId} has finished the full lifecycle.", orderId);
        }
        catch (RequestFailedException ex)
        {
            // Storage errors are normally temporary (e.g. Azurite restarting), so we log it
            // and rethrow. The runtime then puts the message back on the queue to try again.
            _logger.LogError(ex,
                "Storage error while processing order {OrderId} on attempt {DequeueCount}. The message will be retried.",
                orderId, dequeueCount);
            throw;
        }
    }

    /// <summary>
    /// Runs when an order message has failed every retry and been moved to the poison queue.
    /// It logs everything about the failed message as an error so staff can follow it up,
    /// instead of the order just disappearing without a trace.
    /// </summary>
    [Function("ProcessOrderQueuePoison")]
    public void ProcessPoisonMessage(
        [QueueTrigger("order-processing-queue-poison")] string message,
        FunctionContext context)
    {
        var messageId = GetBindingValue(context, "Id");
        var movedAt = GetBindingValue(context, "InsertionTime");

        _logger.LogError(
            "POISON QUEUE: order message {MessageId} failed every retry on order-processing-queue and was " +
            "moved to order-processing-queue-poison at {MovedAt}. Logged here so staff can follow it up. Payload: {Payload}",
            messageId, movedAt, message);
    }

    /// <summary>
    /// Turns the raw queue message into a validated Order. Throws InvalidOrderMessageException
    /// if the message is empty, isn't JSON, or fails validation. That counts as a failed
    /// attempt, so a bad message ends up in the poison queue after the retries run out.
    /// </summary>
    private Order ParseOrder(string message, string messageId)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            _logger.LogError("Message {MessageId} was empty.", messageId);
            throw new InvalidOrderMessageException("The queue message was empty.");
        }

        Order? order;
        try
        {
            order = JsonSerializer.Deserialize<Order>(message, JsonOptions);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Message {MessageId} is not valid order JSON: {Payload}", messageId, message);
            throw new InvalidOrderMessageException("The queue message is not valid JSON.", ex);
        }

        if (order is null)
        {
            _logger.LogError("Message {MessageId} could not be read as an order.", messageId);
            throw new InvalidOrderMessageException("The queue message could not be read as an order.");
        }

        // Same DataAnnotations check the menu functions use (the rules are on the Order class).
        if (!ModelValidator.TryValidate(order, out var validationErrors))
        {
            var errors = string.Join(" | ", validationErrors);
            _logger.LogError("Order in message {MessageId} failed validation: {Errors}", messageId, errors);
            throw new InvalidOrderMessageException($"Order failed validation: {errors}");
        }

        // [MinLength] makes sure the list isn't empty, but not that each SKU actually has a value.
        if (order.SelectedItemSKUs!.Any(string.IsNullOrWhiteSpace))
        {
            _logger.LogError("Order {OrderId} has a blank item SKU.", order.OrderId);
            throw new InvalidOrderMessageException("Every item SKU in the order needs a value.");
        }

        return order;
    }

    /// <summary>
    /// Reads details about the queue message (like Id or DequeueCount) that the runtime
    /// passes in alongside it. Only used for logging, so it falls back to "unknown".
    /// </summary>
    private static string GetBindingValue(FunctionContext context, string key)
    {
        return context.BindingContext.BindingData.TryGetValue(key, out var value) && value is not null
            ? value.ToString()?.Trim('"') ?? "unknown"
            : "unknown";
    }
}

/// <summary>
/// Thrown when a queue message can't be turned into a valid Order.
/// Retrying won't fix a bad message, so it ends up in the poison queue.
/// </summary>
public class InvalidOrderMessageException : Exception
{
    public InvalidOrderMessageException(string message) : base(message) { }

    public InvalidOrderMessageException(string message, Exception innerException) : base(message, innerException) { }
}
