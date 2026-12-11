using Azure;
using Azure.Data.Tables;
using System;

namespace CoffeeNChill.Functions
{
    // This class is to represent a single menu item in Azure Table Storage

    // Reference List:
    // Microsoft Learn (2026) 'Azure Tables client library for .NET',
    // [Online]. Available at: https://learn.microsoft.com/en-us/dotnet/api/overview/azure/data.tables-readme?view=azure-dotnet [Accessed: 12 September 2026]
    // OpenAI. (2023). ChatGPT (Mar 14 version) [Large language model]. https://chat.openai.com/chat [Accessed 12 September 2026] 

    public class MenuItem : ITableEntity
    {

        // The PartitionKey is to represent the food category
        public string PartitionKey { get; set; }

        // The RowKey is to represent the unique ID for the item
        public string RowKey { get; set; }

        // The Timestamp is managed automatically by Azure
        public DateTimeOffset? Timestamp { get; set; }

        // The ETag is managed automatically by Azure for any update safety
        public ETag ETag { get; set; }

        // This is for the name of the food or drink item
        public string Name { get; set; }

        // This is for the price of the item
        public double Price { get; set; }

        // This is whether the item is currently available to buy
        public bool IsAvailable { get; set; }
    }
}
