using Azure;
using CoffeeNChill.Functions.Dtos;
using CoffeeNChill.Functions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Functions;

/// <summary>
/// HTTP-triggered functions for checking orders in the Orders table.
///
///   GET /api/orders            -> GetAllOrders
///   GET /api/orders/{orderId}  -> GetOrderById
///
/// These are what the Postman tests call to prove that ProcessOrderQueue
/// logged the order and moved its status along.
/// </summary>
public class OrderStatusFunctions
{
    private readonly IOrderTableService _orderTableService;
    private readonly ILogger<OrderStatusFunctions> _logger;

    public OrderStatusFunctions(IOrderTableService orderTableService, ILogger<OrderStatusFunctions> logger)
    {
        _orderTableService = orderTableService;
        _logger = logger;
    }

    /// <summary>
    /// Returns every order in the Orders table, newest first.
    /// </summary>
    /// <remarks>
    /// Responses:
    ///   200 OK - list of orders (an empty list when none have been processed yet)
    ///   503 Service Unavailable - storage could not be reached
    /// </remarks>
    [Function("GetAllOrders")]
    public async Task<IActionResult> GetAllOrders(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "orders")] HttpRequest req,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("GetAllOrders triggered.");

        try
        {
            var entities = await _orderTableService.GetAllOrdersAsync(cancellationToken);

            var results = entities
                .Select(OrderResponseDto.FromEntity)
                .OrderByDescending(order => order.OrderTimestamp)
                .ToList();

            return new OkObjectResult(results);
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Storage error while listing orders.");

            return new ObjectResult(
                new ApiErrorDto("Could not reach order storage. Confirm the Azurite container is running."))
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
        }
    }

    /// <summary>
    /// Returns one order and its current status.
    /// </summary>
    /// <remarks>
    /// Responses:
    ///   200 OK - the order was found
    ///   400 Bad Request - no order ID was given
    ///   404 Not Found - no order with that ID (it may still be waiting on the queue)
    ///   503 Service Unavailable - storage could not be reached
    /// </remarks>
    [Function("GetOrderById")]
    public async Task<IActionResult> GetOrderById(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "orders/{orderId}")] HttpRequest req,
        string orderId,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("GetOrderById triggered for {OrderId}.", orderId);

        if (string.IsNullOrWhiteSpace(orderId))
        {
            return new BadRequestObjectResult(new ApiErrorDto("An order ID is required."));
        }

        try
        {
            var entity = await _orderTableService.FindOrderByIdAsync(orderId.Trim(), cancellationToken);

            if (entity is null)
            {
                return new NotFoundObjectResult(
                    new ApiErrorDto($"No order with ID '{orderId}' was found. It may still be waiting on the queue."));
            }

            return new OkObjectResult(OrderResponseDto.FromEntity(entity));
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Storage error while looking up order {OrderId}.", orderId);

            return new ObjectResult(
                new ApiErrorDto("Could not reach order storage. Confirm the Azurite container is running."))
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
        }
    }
}
