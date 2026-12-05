using System.Reflection;
using MindCTF.Plugins;

namespace GZCTF.Services.Plugin;

/// <summary>
/// Runtime record of a discovered plugin, including load and lifecycle failures so the
/// administration UI can surface them.
/// </summary>
internal sealed class PluginDescriptor
{
    public required string Id { get; init; }
    public required PluginMetadata Metadata { get; init; }
    public required string Directory { get; init; }
    public string MainAssemblyPath { get; init; } = string.Empty;

    public IGZCTFPlugin? Instance { get; init; }
    public Assembly? Assembly { get; init; }
    public PluginLoadContext? LoadContext { get; init; }
    public Exception? LoadError { get; init; }

    /// <summary>Whether ConfigureServices completed for this plugin at startup.</summary>
    public bool ServicesRegistered { get; set; }

    public Exception? ServiceError { get; set; }
    public Exception? RuntimeError { get; set; }

    public bool Loaded => Instance is not null && LoadError is null;

    public string? Error => LoadError?.Message ?? ServiceError?.Message ?? RuntimeError?.Message;
}
