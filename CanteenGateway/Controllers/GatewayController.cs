using Microsoft.AspNetCore.Mvc;

namespace CanteenGateway.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GatewayController : ControllerBase
    {
        private readonly ILogger<GatewayController> _logger;

        public GatewayController(ILogger<GatewayController> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Forwards client requests to underlying Azure Functions or Azure Storage.
        /// </summary>
        /// <response code="200">Successfully retrieved data from the Azure backend.</response>
        /// <response code="500">If there is an error connecting to Azure.</response>
        [HttpGet("proxy-to-azure")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status500InternalServerError)]
        public IActionResult GetFromAzureBackend()
        {
            try
            {
                // TODO: Insert your Azure Function HttpClient call or Azure Storage SDK logic here
                _logger.LogInformation("Gateway successfully routed request to Azure backend.");

                return Ok(new
                {
                    status = "Success",
                    message = "Data successfully routed through the API Gateway to Azure Storage/Functions!"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error routing request to Azure.");
                return StatusCode(500, new { error = ex.Message });
            }
        }
    }
}