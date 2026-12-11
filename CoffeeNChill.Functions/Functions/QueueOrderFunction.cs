using System.Text.Json;
using Azure.Storage.Queues;
using CoffeeNChill.Functions.Dtos;
using CoffeeNChill.Functions.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Functions;

public sealed class QueueOrderFunction
{
    private const string QueueName = "order-processing-queue";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly ILogger<QueueOrderFunction> _logger;

    public QueueOrderFunction(ILogger<QueueOrderFunction> logger)
    {
        _logger = logger;
    }

    [Function("QueueOrder")]
    public async Task<IActionResult> QueueOrderAsync([HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "orders/queue")] HttpRequest req, CancellationToken cancellationToken)
    {
        // This variable reads the incoming HTTP request body
        string body;

        using (var reader = new StreamReader(req.Body))
        {
            body = await reader.ReadToEndAsync(cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            return new BadRequestObjectResult(new ApiErrorDto("Request body is empty. Supply an order as JSON."));
        }

        // Convert the JSON request into the order DTO
        QueueOrderRequest? orderRequest;

        try
        {
            orderRequest = JsonSerializer.Deserialize<QueueOrderRequest>(body, JsonOptions);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "QueueOrder received malformed JSON.");

            return new BadRequestObjectResult(new ApiErrorDto("Request body is not valid JSON."));
        }

        if (orderRequest is null)
        {
            return new BadRequestObjectResult(new ApiErrorDto("The order request could not be read."));
        }

        // Validate the order's required properties
        if (!ModelValidator.TryValidate(orderRequest, out var validationErrors))
        {
            return new BadRequestObjectResult(new ApiErrorDto("Validation failed.", validationErrors));
        }

        if (orderRequest.SelectedItemSKUs is null || orderRequest.SelectedItemSKUs.Count == 0 || orderRequest.SelectedItemSKUs.Any(string.IsNullOrWhiteSpace))
        {
            return new BadRequestObjectResult(new ApiErrorDto("SelectedItemSKUs must contain at least one non-empty SKU."));
        }

        // Normalize the values and generate a timestamp if needed
        string orderId = orderRequest.OrderId!.Trim();
        string customerName = orderRequest.CustomerName!.Trim();

        string[] selectedSkus = orderRequest.SelectedItemSKUs.Select(sku => sku.Trim()).ToArray();

        DateTime orderTimestamp = (orderRequest.OrderTimestamp ?? DateTimeOffset.UtcNow).UtcDateTime;

        // Get the storage connection string from the environment
        string? storageConnection = Environment.GetEnvironmentVariable("StorageConnectionString");

        if (string.IsNullOrWhiteSpace(storageConnection))
        {
            storageConnection = Environment.GetEnvironmentVariable("AzureWebJobsStorage");
        }

        if (string.IsNullOrWhiteSpace(storageConnection))
        {
            _logger.LogError("No storage connection string was configured.");

            return new ObjectResult(new ApiErrorDto("Azure Storage is not configured."))
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
        }

        // Build the JSON message
        var orderMessage = new
        {
            OrderId = orderId,
            CustomerName = customerName,
            SelectedItemSKUs = selectedSkus,
            TotalPrice = orderRequest.TotalPrice,
            OrderTimestamp = orderTimestamp
        };

        string messageJson = JsonSerializer.Serialize(orderMessage);

        try
        {
            // 7. Configure Base64 encoding for compatibility with
            // the Azure Functions QueueTrigger added in the next step.
            var queueOptions = new QueueClientOptions
            {
                MessageEncoding = QueueMessageEncoding.Base64
            };

            // Connect to the required queue.
            var queueClient = new QueueClient(
                storageConnection,
                QueueName,
                queueOptions);

            // Create the queue if it does not exist already
            await queueClient.CreateIfNotExistsAsync(
                cancellationToken: cancellationToken);

            // Send the serialized order to Azure Queue Storage
            var sendReceipt = await queueClient.SendMessageAsync(
                messageJson,
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Order {OrderId} added to {QueueName}.",
                orderId,
                QueueName);

            // Return HTTP 202 because processing happens asynchronously
            return new ObjectResult(new
            {
                message = "Order accepted for asynchronous processing.",
                orderId = orderId,
                queueName = QueueName,
                queueMessageId = sendReceipt.Value.MessageId,
                orderTimestamp = orderTimestamp
            })
            {
                StatusCode = StatusCodes.Status202Accepted
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to enqueue order {OrderId}.", orderId);

            return new ObjectResult(new ApiErrorDto("Could not send the order to Azure Queue Storage. " + "Check that Azurite is running and the connection string is correct."))
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
        }
    }
}