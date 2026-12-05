namespace GZCTF.Models.Request.Admin;

/// <summary>
/// Information about an installed plugin.
/// </summary>
public sealed class PluginInfoModel
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string? Author { get; set; }
    public string? Description { get; set; }
    public string? ProjectUrl { get; set; }

    /// <summary>Whether the plugin is enabled. Changes apply at runtime to hooks and plugin APIs.</summary>
    public bool Enabled { get; set; }

    /// <summary>Whether the plugin assembly loaded and produced a plugin instance.</summary>
    public bool Loaded { get; set; }

    /// <summary>Whether the plugin registered its services at startup.</summary>
    public bool ServicesRegistered { get; set; }

    /// <summary>Load, configuration or runtime error, if any.</summary>
    public string? Error { get; set; }

    /// <summary>Directory the plugin was loaded from.</summary>
    public string? Directory { get; set; }
}

/// <summary>
/// Request to enable or disable a plugin.
/// </summary>
public sealed class PluginToggleModel
{
    public bool Enabled { get; set; }
}
