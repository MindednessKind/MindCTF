using System.Net.Http.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace MindCTF.Plugins.Sample;

/// <summary>
/// Posts selected plugin events to the URL configured in <c>SampleWebhook:Url</c>
/// (environment variable <c>GZCTF_SampleWebhook__Url</c>). When the URL is empty the
/// handler only writes a debug log, so the plugin is safe to load by default.
/// </summary>
public sealed class WebhookEventHandler : IPluginEventHandler
{
    public const string HttpClientName = "sample-webhook";

    private readonly IConfiguration _configuration;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<WebhookEventHandler> _logger;

    public WebhookEventHandler(
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory,
        ILogger<WebhookEventHandler> logger)
    {
        _configuration = configuration;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
    }

    public Task OnChallengeSolvedAsync(ChallengeSolvedEvent pluginEvent, CancellationToken cancellationToken = default) =>
        SendAsync("challenge.solved", pluginEvent, cancellationToken);

    public Task OnUserRegisteredAsync(UserRegisteredEvent pluginEvent, CancellationToken cancellationToken = default) =>
        SendAsync("user.registered", pluginEvent, cancellationToken);

    private async Task SendAsync(string eventType, object payload, CancellationToken cancellationToken)
    {
        var url = _configuration["SampleWebhook:Url"];
        if (string.IsNullOrWhiteSpace(url))
        {
            _logger.LogDebug("[sample.webhook] {EventType} received, but SampleWebhook:Url is not configured.",
                eventType);
            return;
        }

        try
        {
            var client = _httpClientFactory.CreateClient(HttpClientName);
            var body = new
            {
                type = eventType,
                occurredAt = DateTimeOffset.UtcNow,
                payload
            };

            using var response = await client.PostAsJsonAsync(url, body, cancellationToken);
            if (!response.IsSuccessStatusCode)
                _logger.LogWarning("[sample.webhook] Delivery of {EventType} failed with HTTP {Status}.",
                    eventType, (int)response.StatusCode);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "[sample.webhook] Delivery of {EventType} failed.", eventType);
        }
    }
}
