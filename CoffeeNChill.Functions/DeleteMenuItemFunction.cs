using System.Net;
using System.Threading.Tasks;
using Azure;
using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions
{

    // This class is for the Azure Function to delete a menu item from Azure Table Storage

    // Reference List:
    // Microsoft Learn (2026) 'Azure Tables client library for .NET',
    // [Online].Available at: https://learn.microsoft.com/en-us/dotnet/api/overview/azure/data.tables-readme?view=azure-dotnet [Accessed: 13 September 2026]
    // OpenAI. (2023). ChatGPT (Mar 14 version) [Large language model]. https://chat.openai.com/chat [Accessed 13 September 2026]
    
    public class DeleteMenuItemFunction
    {
        // This private read-only logger instance is used to write messages to the console
        private readonly ILogger<DeleteMenuItemFunction> _logger;

        // This is the constructor that receives the injected logger tool from Azure
        public DeleteMenuItemFunction(ILogger<DeleteMenuItemFunction> logger)
        {
            _logger = logger;
        }

        // This defines an HTTP DELETE Azure Function that listens for requests on the "menu/{category}/{rowKey}" route
        [Function("DeleteMenuItem")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "delete", Route = "menu/{category}/{rowKey}")] HttpRequestData req,
            string category,
            string rowKey)
        {
            _logger.LogInformation("Processing request to delete menu item with category: {category} and key: {rowKey}", category, rowKey);

            // This is to define the connection string for local storage and the target table name
            string connectionString = "UseDevelopmentStorage=true";
            string tableName = "MenuItems";

            // This is to create the table client tool and make sure that the table exists before attempting deletion
            TableClient tableClient = new TableClient(connectionString, tableName);
            await tableClient.CreateIfNotExistsAsync();

            try
            {
                // This is to attempt to delete the entity from Azure Table Storage using PartitionKey being the category) and RowKey
                await tableClient.DeleteEntityAsync(category, rowKey);
                
                // This is to log a success message once the deletion completes
                _logger.LogInformation("Successfully deleted menu item: {rowKey}", rowKey);

                // This is to create a successful HTTP 200 OK response and send back a confirmation JSON message
                var response = req.CreateResponse(HttpStatusCode.OK);
                await response.WriteAsJsonAsync(new { message = "Menu item deleted successfully", category, rowKey });
                return response;
            }
            // This is to catch any specific Azure errors and handle them gracefully
            catch (RequestFailedException ex) when (ex.Status == (int)HttpStatusCode.NotFound)
            {
                // This is to log a warning that the item could not be found for deletion
                _logger.LogWarning("Menu item not found for deletion: {rowKey}", rowKey);

                // This is to return an HTTP 404 Not Found error response to the user
                var notFoundResponse = req.CreateResponse(HttpStatusCode.NotFound);
                await notFoundResponse.WriteStringAsync("Menu item not found.");
                return notFoundResponse;
            }
        }
    }
}
