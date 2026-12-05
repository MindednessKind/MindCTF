namespace GZCTF.Services.Plugin;

/// <summary>
/// Initializes and shuts down plugin instances with the host lifetime.
/// </summary>
internal sealed class PluginHostedService(
    PluginManager manager,
    IServiceProvider services,
    ILogger<PluginHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var loaded = manager.Plugins.Count(p => p.Loaded);
        logger.LogInformation(
            "Plugin system: {Loaded} of {Discovered} plugin(s) loaded from {Directory}.",
            loaded, manager.Plugins.Count, manager.RootDirectory);

        foreach (var plugin in manager.Plugins.Where(p => p.Error is not null))
            logger.LogWarning("Plugin {PluginId} is unavailable: {Error}", plugin.Id, plugin.Error);

        await manager.InitializeAsync(services, logger, cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) =>
        manager.ShutdownAsync(logger, cancellationToken);
}
