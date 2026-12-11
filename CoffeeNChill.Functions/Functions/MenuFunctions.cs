using System.Text.Json;
using Azure;
using CoffeeNChill.Functions.Dtos;
using CoffeeNChill.Functions.Models;
using CoffeeNChill.Functions.Services;
using CoffeeNChill.Functions.Validation;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Functions;

/// <summary>
/// HTTP-triggered functions for CoffeeNChill menu management.
///
/// This file covers the two endpoints assigned to this group member:
///   POST /api/menu  -> CreateMenuItem
///   GET  /api/menu  -> GetAllMenuItems
///
/// The remaining menu endpoints (category filter, update, delete) are
/// implemented by other group members against the same IMenuTableService.
/// </summary>
public class MenuFunctions
{
    private readonly IMenuTableService _menuTableService;
    private readonly ILogger<MenuFunctions> _logger;

    /// <summary>
    /// Case-insensitive so that clients may send "price" or "Price"
    /// without the request being rejected.
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public MenuFunctions(IMenuTableService menuTableService, ILogger<MenuFunctions> logger)
    {
        _menuTableService = menuTableService;
        _logger = logger;
    }

    /// <summary>
    /// Creates a new menu item in the MenuItems table.
    /// </summary>
    /// <remarks>
    /// Responses:
    ///   201 Created  - item inserted
    ///   400 Bad Request - body missing, malformed JSON, or validation failed
    ///   409 Conflict - that SKU already exists in that category
    ///   503 Service Unavailable - storage could not be reached
    /// </remarks>
    [Function("CreateMenuItem")]
    public async Task<IActionResult> CreateMenuItem(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "menu")] HttpRequest req,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("CreateMenuItem triggered.");

        // --- 1. Read the raw request body ---
        string body;
        using (var reader = new StreamReader(req.Body))
        {
            body = await reader.ReadToEndAsync();
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            _logger.LogWarning("CreateMenuItem called with an empty body.");
            return new BadRequestObjectResult(
                new ApiErrorDto("Request body is empty. Supply a JSON menu item."));
        }

        // --- 2. Deserialise, guarding against malformed JSON ---
        CreateMenuItemDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<CreateMenuItemDto>(body, JsonOptions);
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "CreateMenuItem received malformed JSON.");
            return new BadRequestObjectResult(
                new ApiErrorDto("Request body is not valid JSON."));
        }

        if (dto is null)
        {
            return new BadRequestObjectResult(
                new ApiErrorDto("Request body could not be read as a menu item."));
        }

        // --- 3. Validate against the DataAnnotations rules on the DTO ---
        if (!ModelValidator.TryValidate(dto, out var validationErrors))
        {
            _logger.LogWarning("CreateMenuItem validation failed: {Errors}",
                string.Join(" | ", validationErrors));

            return new BadRequestObjectResult(
                new ApiErrorDto("Validation failed.", validationErrors));
        }

        // --- 4. Map the DTO onto the storage entity ---
        var entity = new MenuItemEntity
        {
            PartitionKey = dto.Category!.Trim(),
            RowKey = dto.Sku!.Trim(),
            Name = dto.Name!.Trim(),
            Description = dto.Description?.Trim() ?? string.Empty,
            Price = dto.Price,
            IsAvailable = dto.IsAvailable
        };

        // --- 5. Persist, translating storage failures into HTTP responses ---
        try
        {
            await _menuTableService.AddMenuItemAsync(entity, cancellationToken);
        }
        catch (RequestFailedException ex) when (ex.Status == 409)
        {
            _logger.LogWarning("Duplicate SKU {Sku} in category {Category}.",
                entity.RowKey, entity.PartitionKey);

            return new ConflictObjectResult(
                new ApiErrorDto($"A menu item with SKU '{entity.RowKey}' already exists in category '{entity.PartitionKey}'."));
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Storage error while creating menu item.");

            return new ObjectResult(
                new ApiErrorDto("Could not reach menu storage. Confirm the Azurite container is running."))
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
        }

        var created = MenuItemResponseDto.FromEntity(entity);

        return new ObjectResult(created)
        {
            StatusCode = StatusCodes.Status201Created
        };
    }

    /// <summary>
    /// Returns every item on the CoffeeNChill menu.
    /// </summary>
    /// <remarks>
    /// Responses:
    ///   200 OK - list of menu items (an empty list when none exist)
    ///   503 Service Unavailable - storage could not be reached
    /// </remarks>
    [Function("GetAllMenuItems")]
    public async Task<IActionResult> GetAllMenuItems(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "menu")] HttpRequest req,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("GetAllMenuItems triggered.");

        try
        {
            var entities = await _menuTableService.GetAllMenuItemsAsync(cancellationToken);

            var results = entities
                .Select(MenuItemResponseDto.FromEntity)
                .OrderBy(item => item.Category)
                .ThenBy(item => item.Sku)
                .ToList();

            // An empty menu is a valid state, not a 404 - the collection
            // resource itself exists, it simply has no members yet.
            return new OkObjectResult(results);
        }
        catch (RequestFailedException ex)
        {
            _logger.LogError(ex, "Storage error while listing menu items.");

            return new ObjectResult(
                new ApiErrorDto("Could not reach menu storage. Confirm the Azurite container is running."))
            {
                StatusCode = StatusCodes.Status503ServiceUnavailable
            };
        }
    }
}
