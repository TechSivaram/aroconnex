using AroConnex.Api.Smart;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AroConnex.Api.Controllers;

[ApiController]
[AllowAnonymous]
[Route(".well-known/smart-configuration")]
[Produces("application/json")]
public sealed class SmartConfigurationController(SmartConfigurationService configurationService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyDictionary<string, object>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        try
        {
            var configuration = await configurationService.GetConfigurationAsync(cancellationToken);
            return Ok(configuration);
        }
        catch (SmartConfigurationUnavailableException)
        {
            return Problem(
                title: "SMART configuration is temporarily unavailable.",
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
    }
}
