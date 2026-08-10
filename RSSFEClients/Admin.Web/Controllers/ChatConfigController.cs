using Microsoft.AspNetCore.Mvc;

namespace RainShineStore.Admin.Web.Controllers;

public record ChatClientConfig(string ChatApiBaseUrl, string HubPath);

/// <summary>
/// Exposes the configuration needed for the support-agent chat client
/// (reuses the same wwwroot/js/chat-client.js + signalr.min.js already
/// staged in wwwroot/lib as RainShineStore.Web's client-to-client chat) to
/// receive and respond to live customer support conversations.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ChatConfigController(IConfiguration configuration) : ControllerBase
{
    [HttpGet]
    public ActionResult<ChatClientConfig> Get()
    {
        var baseUrl = configuration["ChatApi:BaseUrl"] ?? "https+http://chat-api";
        return Ok(new ChatClientConfig(baseUrl, "/hubs/chat"));
    }
}
