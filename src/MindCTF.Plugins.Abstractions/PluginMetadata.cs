namespace MindCTF.Plugins;

/// <summary>
/// Metadata that describes a plugin to the host and the administration UI.
/// </summary>
public sealed record PluginMetadata
{
    /// <summary>
    /// Unique, stable plugin identifier. Lowercase letters, digits, dots, dashes and underscores.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    /// Human readable plugin name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Plugin version, for example <c>1.0.0</c>.
    /// </summary>
    public string Version { get; init; } = "1.0.0";

    /// <summary>
    /// Plugin author or organization.
    /// </summary>
    public string? Author { get; init; }

    /// <summary>
    /// Short description shown in the administration UI.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    /// Optional link to the plugin's source code or documentation.
    /// </summary>
    public string? ProjectUrl { get; init; }
}
