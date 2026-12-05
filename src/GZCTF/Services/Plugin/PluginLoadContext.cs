using System.Reflection;
using System.Runtime.Loader;

namespace GZCTF.Services.Plugin;

/// <summary>
/// Loads a plugin and its private dependencies. Host and abstraction assemblies are
/// deliberately resolved from the default context to keep type identity shared.
/// </summary>
internal sealed class PluginLoadContext(string componentPath) : AssemblyLoadContext(isCollectible: false)
{
    private readonly AssemblyDependencyResolver _resolver = new(componentPath);

    protected override Assembly? Load(AssemblyName assemblyName)
    {
        if (assemblyName.Name is PluginConstants.AbstractionsAssemblyName or PluginConstants.HostAssemblyName)
            return null;

        var path = _resolver.ResolveAssemblyToPath(assemblyName);
        return path is null ? null : LoadFromAssemblyPath(path);
    }

    protected override IntPtr LoadUnmanagedDll(string unmanagedDllName)
    {
        var path = _resolver.ResolveUnmanagedDllToPath(unmanagedDllName);
        return path is null ? IntPtr.Zero : LoadUnmanagedDllFromPath(path);
    }
}
