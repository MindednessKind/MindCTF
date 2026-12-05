using Microsoft.Extensions.Configuration;

namespace MindCTF.Plugins;

/// <summary>
/// Per-plugin context provided by the host while the plugin is configured.
/// </summary>
public interface IPluginContext
{
    /// <summary>
    /// The plugin identifier from <see cref="PluginMetadata.Id"/>.
    /// </summary>
    string PluginId { get; }

    /// <summary>
    /// Directory the plugin was loaded from.
    /// </summary>
    string PluginDirectory { get; }

    /// <summary>
    /// Writable directory reserved for this plugin's files. The directory is created by the host.
    /// </summary>
    string DataDirectory { get; }

    /// <summary>
    /// The host configuration.
    /// </summary>
    IConfiguration Configuration { get; }

    /// <summary>
    /// Registers an event handler for this plugin. Handlers are resolved from a service scope
    /// for every event and support constructor injection.
    /// </summary>
    /// <typeparam name="THandler">Handler type with a public constructor.</typeparam>
    void AddEventHandler<THandler>() where THandler : class, IPluginEventHandler;
}
