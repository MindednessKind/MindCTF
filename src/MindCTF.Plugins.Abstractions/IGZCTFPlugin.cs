using Microsoft.Extensions.DependencyInjection;

namespace MindCTF.Plugins;

/// <summary>
/// Entry point of a MindCTF plugin. Implementations must have a public parameterless constructor.
/// </summary>
/// <remarks>
/// Plugins run in-process and are trusted code. Only install plugins you trust.
/// </remarks>
public interface IGZCTFPlugin
{
    /// <summary>
    /// Metadata used to identify and display the plugin.
    /// </summary>
    PluginMetadata Metadata { get; }

    /// <summary>
    /// Registers the plugin's services, hosted services and event handlers.
    /// </summary>
    /// <param name="services">The host service collection.</param>
    /// <param name="context">Context for the plugin being configured.</param>
    void ConfigureServices(IServiceCollection services, IPluginContext context);

    /// <summary>
    /// Called after the host service provider has been built.
    /// </summary>
    Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    /// <summary>
    /// Called when the host is shutting down.
    /// </summary>
    Task ShutdownAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}
