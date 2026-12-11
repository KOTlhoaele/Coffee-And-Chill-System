using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using System.Net;

namespace CoffeeNChill.Functions
{
    internal class DocumentFunctions
    {

        //Connnection setup
        private readonly string connectionString = Environment.GetEnvironmentVariable("AzureWebJobsStorage") ?? "UseDevelopmentStorage=true";
        private const string containerName = "staff-docs";

        //connecting to teh storage by setting the blob service client using the connection string and making sure container is there
        [Function("UploadStaffDocument")]
        public async Task<HttpResponseData> Upload(

            [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "documents/upload")] HttpRequestData req,
            FunctionContext executionContext)

        {
            var logger = executionContext.GetLogger("UploadStaffDocument");

            //Initialising blob container client
            BlobServiceClient blobServiceClient = new BlobServiceClient(connectionString);
            BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(containerName);
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);

            //Gets and reads the file name
            var queryParams = System.Web.HttpUtility.ParseQueryString(req.Url.Query);
            string fileName = queryParams["filename"] ?? $"document_{Guid.NewGuid()}.pdf";

            BlobClient blobClient = containerClient.GetBlobClient(fileName);

            //Takes the data and uploads it to azurite 
            using (var stream = req.Body)
            {
                await blobClient.UploadAsync(stream, overwrite: true);
            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteStringAsync($"Successfully uploaded {fileName} to staff-docs blob storage.");
            return response;

        }

        [Function("ListStaffDocuments")]
        //Asking or quering azure for the a list of the blobs stored inside while loopong through the files
        public async Task<HttpResponseData> ListDocuments(

        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "documents")] HttpRequestData req,
        FunctionContext executionContext)
        {
            BlobServiceClient blobServiceClient = new BlobServiceClient(connectionString);
            BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(containerName);
            await containerClient.CreateIfNotExistsAsync();

            var documents = new System.Collections.Generic.List<object>();


            // Listing blobs with metadata (name, size, last modified)
            await foreach (BlobItem blobItem in containerClient.GetBlobsAsync())
            {
                documents.Add(new
                {
                    Name = blobItem.Name,
                    Size = blobItem.Properties.ContentLength,
                    LastModified = blobItem.Properties.LastModified
                });

            }

            var response = req.CreateResponse(HttpStatusCode.OK);
            await response.WriteAsJsonAsync(documents);
            return response;

        }

        [Function("DownloadStaffDocument")]
        public async Task<HttpResponseData> DownloadDocument(
            //Taking the file name of the url route
            [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "documents/download/{fileName}")] HttpRequestData req,
            string fileName,
            FunctionContext executionContext)
        {
            BlobServiceClient blobServiceClient = new BlobServiceClient(connectionString);
            BlobContainerClient containerClient = blobServiceClient.GetBlobContainerClient(containerName);
            BlobClient blobClient = containerClient.GetBlobClient(fileName);

            //Checking if it is there if not it will display "not found"
            if (!await blobClient.ExistsAsync())
            {
                return req.CreateResponse(HttpStatusCode.NotFound);

            }

            var downloadResult = await blobClient.DownloadAsync();

            //If it is there it will allow the user to download the file by downloading the data and cpying the bytes
            var response = req.CreateResponse(HttpStatusCode.OK);
            response.Headers.Add("Content-Type", downloadResult.Value.ContentType ?? "application/octet-stream");

            await downloadResult.Value.Content.CopyToAsync(response.Body);
            return response;

        }

    }
}
//Kamil Mrzygód Azure for Developers Second Edition Implement rich Azure PaaS ecosystems using containers, serverless services, and storage solutions
//Google. (2026). Gemini. Available at: https://gemini.google.com [Accessed 13 September 2026].
//Microsoft. (2026).[Online].Available at: https://learn.microsoft.com/en-us/dotnet/api/overview/azure/storage.blobs-readme?view=azure-dotnet [Accessed: 13 September 2026]