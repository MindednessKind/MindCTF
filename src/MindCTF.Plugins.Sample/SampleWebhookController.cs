using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace MindCTF.Plugins.Sample;

/// <summary>
/// Demonstrates that controllers shipped by a plugin are discovered by the host.
/// The endpoint is public; real plugins should add their own authentication.
/// </summary>
[ApiController]
[Route("api/plugins/sample-webhook")]
public sealed class SampleWebhookController(IConfiguration configuration) : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        var configured = !string.IsNullOrWhiteSpace(configuration["SampleWebhook:Url"]);
        return Ok($"sample.webhook is running. Webhook configured: {configured}.");
    }
}
