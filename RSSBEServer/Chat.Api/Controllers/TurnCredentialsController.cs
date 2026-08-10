using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RainShineStore.Chat.Api.Services;

namespace RainShineStore.Chat.Api.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/chat/[controller]")]
public class TurnCredentialsController(TurnCredentialService turnCredentialService) : ControllerBase
{
    /// <summary>
    /// Mints short-lived ICE server (STUN/TURN) credentials for the calling user so
    /// their browser can establish a WebRTC connection through the Coturn server.
    /// </summary>
    [HttpGet]
    public ActionResult<IceServerCredential> GetCredentials()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        return Ok(turnCredentialService.CreateCredential(userId));
    }
}
