namespace GZCTF.Services.Plugin;

internal static class PluginConstants
{
    /// <summary>
    /// Assembly name of the shared plugin abstraction. It must always resolve from the
    /// default load context so host and plugins share the same types.
    /// </summary>
    public const string AbstractionsAssemblyName = "MindCTF.Plugins.Abstractions";

    /// <summary>
    /// Host assembly name. Plugins must not carry their own copy.
    /// </summary>
    public const string HostAssemblyName = "GZCTF";

    public const string DefaultDirectoryName = "plugins";
}
