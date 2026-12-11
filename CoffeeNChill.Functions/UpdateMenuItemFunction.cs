using System.IO;
using System.Net;
using System.Text.Json;
using System.Threading.Tasks;
using Azure;
using Azure.Data.Tables;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions
{
    // This class is for the Azure Function to update an existing menu item in the Azure Table Storage.

    // Reference List:
    // Microsoft Learn (2026) 'Azure Tables client library for .NET',
    // [Online]. Available at: https://learn.microsoft.com/en-us/dotnet/api/overview/azure/data.tables-readme?view=azure-dotnet [Accessed: 13 September 2026]
    // OpenAI. (2023). ChatGPT (Mar 14 version) [Large language model]. https://chat.openai.com/chat [Accessed 13 September 2026]
    
    public class UpdateMenuItemFunction
    {
        // This is to declare a private box to hold the logger tool
        private readonly ILogger<UpdateMenuItemFunction> _logger;

        // This is the Constructor method that Azure automatically calls when the function starts
        public UpdateMenuItemFunction(ILogger<UpdateMenuItemFunction> logger)
        {
            // This is to take the logger tool that Azure hands over and saves it into the private box being _logger
            _logger = logger;
        }

        // This defines an HTTP PUT Azure Function that listens for requests on the "menu/{category}/{rowKey}" route
        [Function("UpdateMenuItem")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "menu/{category}/{rowKey}")] HttpRequestData req,
            string category,
            string rowKey)
        {
            _logger.LogInformation("Processing request to update menu item with category: {category} and key: {rowKey}", category, rowKey);

            // This is to read the updated data from the incoming request body
            string requestBody = await new StreamReader(req.Body).ReadToEndAsync();
            var updatedItem = JsonSerializer.Deserialize<MenuItem>(requestBody);

            if (updatedItem == null)
            {
                var badResponse = req.CreateResponse(HttpStatusCode.BadRequest);
                await badResponse.WriteStringAsync("Invalid request body.");
                return badResponse;
            }

            string connectionString = "UseDevelopmentStorage=true";
            string tableName = "MenuItems";

            TableClient tableClient = new TableClient(connectionString, tableName);
            await tableClient.CreateIfNotExistsAsync();

            // This is to make sure that the PartitionKey and RowKey match the route parameters
            updatedItem.PartitionKey = category;
            updatedItem.RowKey = rowKey;

            // This is to upsert the entity so it updates it if it exists or inserts it if it doesn't
            await tableClient.UpsertEntityAsync(updatedItem, TableUpdateMode.Replace);

            _logger.LogInformation("Successfully updated menu item: {rowKey}", rowKey);

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(new { message = "Menu item updated successfully", updatedItem });

            return response;
        }
    }
}