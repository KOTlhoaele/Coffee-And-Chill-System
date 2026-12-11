using CoffeeNChill.Functions.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Entry point for the .NET 8 isolated worker host.
//
// ConfigureFunctionsWebApplication() enables the ASP.NET Core integration,
// which is what lets the functions accept HttpRequest and return
// IActionResult (OkObjectResult, BadRequestObjectResult, and so on).
var host = new HostBuilder()
    .ConfigureFunctionsWebApplication()
    .ConfigureServices(services =>
    {
        // MenuFunctions (CreateMenuItem + GetAllMenuItems) asks for an IMenuTableService
        // in its constructor, so it has to be registered here, otherwise the host
        // can't create the class and those two endpoints fail at runtime.
        // Registered as a singleton so the same TableClient gets reused and the
        // "does the table exist" check only runs once instead of on every request.
        services.AddSingleton<IMenuTableService, MenuTableService>();

        // Part 2: ProcessOrderQueue and the GET order endpoints use this to talk
        // to the Orders table. Singleton for the same reasons as above.
        services.AddSingleton<IOrderTableService, OrderTableService>();

        // Note: some of the other functions (like UpdateMenuItemFunction) still make
        // their own TableClient inside the function, so they don't need anything here.
    })
    .Build();

host.Run();
