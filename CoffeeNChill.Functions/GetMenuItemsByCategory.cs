using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using Azure.Data.Tables;
using System.Collections.Generic;
using System.Net;

namespace CoffeeNChill.Functions
{

    // This class is so that Azure Function retrieves the menu items filtered by category under PartitionKey

    // Reference List:
    // Microsoft Learn (2026) 'Azure Tables client library for .NET',
    // [Online]. Available at: https://learn.microsoft.com/en-us/dotnet/api/overview/azure/data.tables-readme?view=azure-dotnet [Accessed: 12 September 2026]
    // OpenAI. (2023). ChatGPT (Mar 14 version) [Large language model]. https://chat.openai.com/chat [Accessed 12 September 2026]

    public class GetMenuItemsByCategoryFunction
    {
        private readonly ILogger<GetMenuItemsByCategoryFunction> _logger;

        public GetMenuItemsByCategoryFunction(ILogger<GetMenuItemsByCategoryFunction> logger)
        {
            _logger = logger;
        }

        [Function("GetMenuItemsByCategory")]
        public async Task<HttpResponseData> Run(
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "menu/category/{category}")] HttpRequestData req,
            string category)
        {
            _logger.LogInformation("Processing request to get menu items for category: {category}", category);

            // This is to connect to the local Azure Storage emulator being Azurite
            string connectionString = Environment.GetEnvironmentVariable("AzureWebJobsStorage") ?? "UseDevelopmentStorage=true";
            string tableName = "MenuItems";

            TableClient tableClient = new TableClient(connectionString, tableName);

            // This is to create the table automatically if it does not exist yet
            await tableClient.CreateIfNotExistsAsync();

            // This is to create a simple list to store the retrieved items
            var menuList = new List<MenuItem>();

            // This is the filter table entities where PartitionKey matches the category provided in the URL
            string filter = $"PartitionKey eq '{category}'";

            foreach (MenuItem item in tableClient.Query<MenuItem>(filter))
            {
                menuList.Add(item);
            }

            // This is to send back a 200 OK HTTP response which contains the list as JSON
            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(menuList);

            return response;
        }
    }
}