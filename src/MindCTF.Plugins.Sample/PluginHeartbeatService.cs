using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace MindCTF.Plugins.Sample;

/// <summary>
/// Demonstrates a plugin-owned background task.
/// </summary>
public sealed class PluginHeartbeatService(ILogger<PluginHeartbeatService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("[sample.webhook] Heartbeat service started.");

        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5));
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
                logger.LogInformation("[sample.webhook] Heartbeat at {Time}.", DateTimeOffset.UtcNow);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }

        logger.LogInformation("[sample.webhook] Heartbeat service stopped.");
    }
}
