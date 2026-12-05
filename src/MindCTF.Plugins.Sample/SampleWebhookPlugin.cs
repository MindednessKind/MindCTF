using Microsoft.Extensions.DependencyInjection;

namespace MindCTF.Plugins.Sample;

/// <summary>
/// Example plugin that demonstrates the three extension points:
/// event hooks, a hosted background service and a custom HTTP controller.
/// </summary>
public sealed class SampleWebhookPlugin : IGZCTFPlugin
{
    public PluginMetadata Metadata => new()
    {
        Id = "sample.webhook",
        Name = "Sample Webhook Notifier",
        Version = "1.0.0",
        Author = "MindCTF",
        Description =
            "Sends challenge solved and user registration events to an HTTP webhook. " +
            "Also runs a heartbeat background service and exposes GET /api/plugins/sample-webhook.",
        ProjectUrl = "https://github.com/MindednessKind/MindCTF"
    };

    public void ConfigureServices(IServiceCollection services, IPluginContext context)
    {
        services.AddHttpClient(WebhookEventHandler.HttpClientName);
        services.AddHostedService<PluginHeartbeatService>();

        context.AddEventHandler<WebhookEventHandler>();
    }
}
