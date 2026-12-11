# PART 1
### ST10443371 Containerization and Docker Setup

This sections details the docker commands to setup and run docker.
Firstly, open powershell within the folder that contains the `CoffeeNChill.sln` file.

#### 1. Set image names
```powershell
$dockerUser = 'YOUR_DOCKERHUB_USERNAME'
```
```powershell
$functionsImage = "${dockerUser}/coffeenchill-functions:v1.0"
```
```powershell
$azuriteImage = "${dockerUser}/coffeenchill-azurite:v1.0"
```
```powershell
. ./docs/docker-storage.ps1
```

#### 2. Create docker network and persistent storage
```powershell
docker network create coffeenchill-network
```
```powershell
docker volume create coffeenchill-azurite-data
```

#### 3. Pull, tag and run Azurite
```powershell
docker pull mcr.microsoft.com/azure-storage/azurite:latest
```
```powershell
docker tag mcr.microsoft.com/azure-storage/azurite:latest $azuriteImage
```
```powershell
docker run -d --name coffeenchill-azurite --network coffeenchill-network -p 127.0.0.1:10000:10000 -p 127.0.0.1:10001:10001 -p 127.0.0.1:10002:10002 -v coffeenchill-azurite-data:/data $azuriteImage azurite --location /data --blobHost 0.0.0.0 --queueHost 0.0.0.0 --tableHost 0.0.0.0 --disableProductStyleUrl
```
```powershell
docker logs coffeenchill-azurite
```
#### 4. Build the functions image
```powershell
docker build --pull -t $functionsImage ./CoffeeNChill.Functions
```
#### 5. Run the functions container
```powershell
docker run -d --name coffeenchill-functions --network coffeenchill-network -p 127.0.0.1:7071:80 -e "AzureWebJobsStorage=$storageConnection" -e "StorageConnectionString=$storageConnection" $functionsImage
```
```powershell
docker logs coffeenchill-functions
```
```powershell
docker ps
```

#### 6. Publish both images to Docker Hub
```powershell
docker login
```
```powershell
docker push $functionsImage
```
```powershell
docker push $azuriteImage
```

### ST10472401 Work Section

This folder holds the exported Postman collection and environment used to
verify all HTTP endpoints in Part 1.

Files to be added here:
- `CoffeeNChill.postman_collection.json`
- `CoffeeNChill.postman_environment.json`

### ST10444722: Canteen Menu Management Module

* **Tech Stack:** .NET 8 Azure Functions (Isolated Worker Model), Azure Table Storage.
* **Functionality:** Manages canteen menu items using PartitionKeys for efficient querying.
* **Endpoints Developed & Tested:**
  * **`GET /api/menu` & `GET /api/menu/category/{category}`**: Fetches and filters menu entities by partition key.
  * **`POST /api/menu`**: Creates new menu records.
  * **`PUT /api/menu/{category}/{id}`**: Updates item details such as price or availability status.
  * **`DELETE /api/menu/{category}/{id}`**: Removes an item from the menu.
* **Testing:** Validated locally against `http://localhost:7071` using Postman automated JavaScript test scripts verifying successful `200 OK` responses (e.g., testing PUT and DELETE requests on items like `bev-001` in the Beverages category).


### ST10444823: Staff Document Management Module

* **Tech Stack:** C# Isolated Azure Functions, `Azure.Storage.Blobs` NuGet package, and Azurite local storage emulator.
* **Storage Infrastructure:** Configured and utilized the `staff-docs` Azure Blob Storage container for operational file management.
* **Endpoints Developed & Tested:**
  * **`POST /api/documents/upload`**: Handles stream-based binary file uploads (such as operational manuals and PDFs) directly to blob storage.
  * **`GET /api/documents`**: Retrieves and lists all stored documents in the container, returning metadata including file names, sizes, and last modified timestamps as a JSON array.
  * **`GET /api/documents/download/{fileName}`**: Securely streams requested files back to the client for download.
* **Testing:** Fully validated locally using Dockerized Azurite and Postman (with collection saved in `/docs`).

### Getting Started & Local Execution
* Configure your `local.settings.json` file with `"AzureWebJobsStorage": "UseDevelopmentStorage=true"`.
* Open a terminal in the project root and start the Functions host:

```bash
func start
```

# PART 2

## ST10444722 - Docker Compose and Containerization

For this section of the work that had to be done it covers the backend services, local storage emulation and API testing artifacts for the CoffeeNChill Canteen Management System.

## Architecture & Services
The backend is built by using the **.NET 8 Azure Functions (Isolated Worker Model)** and it is orchestrated through the Docker Compose alongside **Azurite** for local Azure Storage emulation (Tables, Blobs, and Queues).

*   **Azure Functions Host Service:** This uses the published container image `kotlhoaele/coffeenchill-functions:v2.1` that is hosted on Docker Hub.
*   **Azurite Storage Emulation Service (`azurite_emulation`):** This is configured with explicit host bindings (`0.0.0.0`) to handle the cross-container network communication smoothly.

---   
## Postman Collection Verification
All the API endpoints are verified by using the automated Postman tests. The exported Postman collection JSON file is included directly in the root directory of this repository for review.

How to View and Run the Postman Tests:

1.Locate the exported Postman collection JSON file in this repository's file list.

2.Open Postman, click the Import button in the top-left corner and then upload or drag the JSON file into your ownworkspace.

3.Make sure that your local Docker containers are running by entering docker-compose up -d in your terminal.

4.Select the imported requests like GET /api/menu/category/{category} then click Send after.

5.Check the Test Results tab in the response panel to view the green checkmarks which would confirm that all automated assertions pass successfully with a 200 OK status.

## Getting Started & Running with Docker Compose

1. Make sure you have **Docker Desktop** installed and running on your machine.
2. Open a terminal in the root directory of the repository where the `docker-compose.yml` file is located.
3. Spin up the entire container stack in detached mode by running:
```powershell
   docker-compose up -d
```

## Changelog
* **v2.1 Update:** Updated `docker-compose.yml` to reference the published Docker Hub image (`kotlhoaele/coffeenchill-functions:v2.1`) and configured Azurite with `0.0.0.0` host bindings to resolve container networking timeouts.
* **Testing:** Added automated Postman test scripts and integrated the collection JSON file into the repository root for endpoint verification.

## Reference List 

1. Docker (2026) Get started. [Online].Available at: https://docs.docker.com/get-started/
   [Accessed: 07 October 2026]

2. GeeksforGeeks (17 Dec, 2025) Docker Compose YAML explained: A deep dive into configuration. [Online].Available at: https://www.geeksforgeeks.org/devops/docker-compose-yaml-explained-a-deep-dive-into-configuration/
[Accessed: 08 October 2026]

3. OpenAI.2024.Chat-GPT (Version 3.5). [Large language model]. Available at: https://chat.openai.com/
   [Accessed: 08 October 2026]
   
---
## ST10444823 - Docker Compose Setup & Demonstration 

This section covers the multi-container orchestration for the CoffeeNChill Canteen Management System using a root-level `docker-compose.yml` file to unify the application and local storage services.

### Architecture & Services
The stack integrates the Azure Functions host and the Azure Storage emulator onto a single shared bridge network (`coffeenchill-network`):

*   **Azure Functions Host (`coffeenchill-functions`):** Pulls the pre-built team application image (`kotlhoaele/coffeenchill-functions:v2.1`) directly from Docker Hub, mapping local port `7071` to container port `80`.
*   **Azurite Storage Emulation Service (`azurite`):** Runs the official Microsoft storage emulator image (`mcr.microsoft.com/azure-storage/azurite:latest`) with persistent named volume storage (`coffeenchill-azurite-data`) mapped to data directories for Blobs (`10000`), Queues (`10001`), and Tables (`10002`).

## Getting Started & Running with Docker Compose

1. Make sure you have **Docker Desktop** installed and running on your machine.
2. Open a terminal in the root directory of the repository where the `docker-compose.yml` file is located.
3. Spin up the entire container stack in detached mode by running:
```powershell
   docker-compose up -d
```
4. To stop operation run:
```powershell
   docker-compose down
```

## Changelog
* **v2.1 Update:** Implemented root-level docker-compose.yml orchestration combining Azure Functions and Azurite storage emulation.
* **v2.1.1 Update:** Configured explicit host bindings (0.0.0.0) and persistent volume mappings (coffeenchill-azurite-data) to ensure local data persistence across container restarts.

## Reference:

- GeeksforGeeks (2026) Docker Compose. Available at: https://www.geeksforgeeks.org/devops/docker-compose/ (Accessed: 12 October 2026).
- Google (2026) Gemini. Available at: https://gemini.google.com/app (Accessed: 12 October 2026).
---
## ST10472401 - Queue-Triggered Order Processing

* **Tech Stack:** .NET 8 Azure Functions (Isolated Worker Model), Azure Storage Queues, Azure Table Storage, Azurite.
* **Functionality:** `ProcessOrderQueue` uses `[QueueTrigger("order-processing-queue")]`, so it runs automatically as soon as an order lands on the queue (Microsoft, n.d.). For each order it:
  1. parses the JSON message into an `Order` object and validates it,
  2. saves it to the **Orders** table (PartitionKey = OrderDate, RowKey = OrderId, Status = `Received`),
  3. moves the status through `Received → Preparing → Ready → Collected`, 5 seconds apart so you can watch it change.
* **Failure Handling:** If an order can't be processed (e.g. invalid JSON or missing fields), it gets retried 3 times and then moved to `order-processing-queue-poison`. `ProcessOrderQueuePoison` then logs the full message so staff can follow it up. The retry and polling settings are in `host.json`.
* **Endpoints Developed & Tested:**
  * **`GET /api/orders`**: Lists all orders, newest first.
  * **`GET /api/orders/{orderId}`**: Returns one order and its current status, or a 404 if it doesn't exist.
* **Testing:** Tested locally against Azurite. The **Orders** folder in `docs/CoffeeNChill-Canteen-API.postman_collection.json` tests the GET endpoints and runs an end-to-end flow: **Place Order** sends an order to `POST /api/orders/queue`, then **Check Order Status** waits 20 seconds and confirms it reached `Collected`.
* **AI Use:** Claude (Anthropic, 2026) was used to help plan, write and debug parts of this module. I ran and tested all of the code myself.

### Changelog

**2026-10-07**
- Added the `Microsoft.Azure.Functions.Worker.Extensions.Storage.Queues` package so the app can use queue triggers. *(ST10472401)*
- Fixed `Program.cs` so `IMenuTableService` is registered again. CreateMenuItem and GetAllMenuItems were failing at runtime without it. *(ST10472401)*

**2026-10-08**
- Added the `Order` model, `OrderEntity` and `OrderStatus` for the new Orders table. *(ST10472401)*
- Added `IOrderTableService` and `OrderTableService` for saving orders and updating their status. *(ST10472401)*
- Added the `ProcessOrderQueue` queue trigger and the `ProcessOrderQueuePoison` poison queue handler. *(ST10472401)*
- Configured queue polling, retries and Base64 message encoding in `host.json`. *(ST10472401)*
- Added `GET /api/orders` and `GET /api/orders/{orderId}` for checking order status. *(ST10472401)*
- Added Postman tests for the Orders endpoints. *(ST10472401)*

**2026-10-09**
- Added the `POST /api/orders/queue` producer endpoint (`QueueOrderFunction` and `QueueOrderRequest`). *(ST10443371)*
- Added the end-to-end order flow tests to Postman (Place Order → Check Order Status). *(ST10472401)*
- Matched the `Order` validation limits to `QueueOrderRequest` so accepted orders aren't rejected later. *(ST10472401)*

### References
- Anthropic (2026) *Claude* [Large language model]. Available at: https://claude.ai (Accessed: 9 October 2026).
- Microsoft (n.d.) *Azure Queue storage trigger and bindings for Azure Functions overview*. Microsoft Learn. Available at: https://learn.microsoft.com/azure/azure-functions/functions-bindings-storage-queue (Accessed: 7 October 2026).

---
## ST10443371 - Queue Order Producer Endpoint

* **Tech Stack:** .NET 8 Azure Functions (Isolated Worker Model), Azure Storage Queues, `Azure.Storage.Queues`, Azurite.
* **Functionality:** `QueueOrderFunction` exposes `POST /api/orders/queue` to accept order details from a client and place the order onto the `order-processing-queue`. For each request it:
  1. reads the incoming JSON request and deserializes it into a `QueueOrderRequest` object,
  2. validates the order details, including the order ID, customer name, selected item SKUs and total price,
  3. generates an order timestamp if one is not supplied,
  4. serializes the validated order into JSON and sends it to Azure Storage Queue,
  5. returns an HTTP `202 Accepted` response when the message has been queued successfully.
* **Validation and Error Handling:** The request uses data annotations to check required fields, string lengths, item selection and the permitted total price range. Invalid requests should return an appropriate HTTP `400 Bad Request` response, while queue or storage failures should be handled as errors rather than reported as successful submissions.
* **Queue Configuration:** The producer sends messages to `order-processing-queue`. The queue is used by the `ProcessOrderQueue` function developed for the queue-triggered processing component. Base64 message encoding is configured for compatibility with the queue-processing setup.
* **Endpoints Developed & Tested:**
  * **`POST /api/orders/queue`**: Accepts an order as JSON, validates the supplied details and queues the message for processing.
* **Testing:** Tested locally using Postman and Azurite. The request uses the sample order structure specified in the POE, including `OrderId`, `CustomerName`, `SelectedItemSKUs`, `TotalPrice` and `OrderTimestamp`. Tests should cover a valid order, an omitted timestamp, missing required fields, an empty SKU list and an invalid total price. The queued message can then be processed by the queue-triggered function.
* **AI Use:** ChatGPT (OpenAI, 2026) was used to assist with planning, implementation guidance and debugging. I reviewed, ran and tested the code as part of the development process.

### Changelog

**2026-10-09**
- Added the `Azure.Storage.Queues` package for sending messages to Azure Storage Queue. *(ST10443371)*
- Added `QueueOrderRequest` to represent and validate incoming order details. *(ST10443371)*
- Added `QueueOrderFunction` with the `POST /api/orders/queue` producer endpoint. *(ST10443371)*
- Added JSON serialization and queue message submission for `order-processing-queue`. *(ST10443371)*
- Added request validation and error handling for invalid order submissions. *(ST10443371)*

**2026-10-10**
- Added Postman tests for the order-processing API endpoint to verify that order requests are handled correctly.

### References
- Microsoft (n.d.) *Azure Queue Storage client library for .NET*. Microsoft Learn. Available at: https://learn.microsoft.com/dotnet/api/overview/azure/storage.queues-readme (Accessed: 8 October 2026).
- OpenAI (2026) *ChatGPT* [Large language model]. Available at: https://chatgpt.com/ (Accessed: 9 October 2026).

---
## YouTube Video Demonstration
https://youtu.be/G3b2otgGq34
