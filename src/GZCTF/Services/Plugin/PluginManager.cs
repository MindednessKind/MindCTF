using System.Reflection;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MindCTF.Plugins;

namespace GZCTF.Services.Plugin;

/// <summary>
/// Discovers plugins from the plugin directory, registers their services with the host
/// and keeps runtime metadata for the administration UI.
/// </summary>
internal sealed class PluginManager
{
    private static readonly Regex IdPattern = new("^[a-z0-9][a-z0-9._-]{0,63}$", RegexOptions.Compiled);

    private readonly IConfiguration _configuration;
    private readonly PluginStateStore _stateStore;
    private readonly PluginHandlerRegistry _handlerRegistry;

    private readonly List<PluginDescriptor> _plugins = [];
    private readonly Dictionary<string, PluginDescriptor> _byId = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<Assembly, string> _assemblyToPlugin = [];

    public PluginManager(
        IConfiguration configuration,
        PluginStateStore stateStore,
        PluginHandlerRegistry handlerRegistry)
    {
        _configuration = configuration;
        _stateStore = stateStore;
        _handlerRegistry = handlerRegistry;
        RootDirectory = ResolveRoot(configuration);
    }

    /// <summary>Directory scanned for plugins.</summary>
    public string RootDirectory { get; }

    public IReadOnlyList<PluginDescriptor> Plugins => _plugins;

    public bool IsEnabled(string id) => _stateStore.IsEnabled(id);

    public bool TryGetPluginId(Assembly assembly, out string id) =>
        _assemblyToPlugin.TryGetValue(assembly, out id!);

    /// <summary>
    /// Scans the plugin directory. Every immediate subdirectory is treated as one plugin
    /// package; loose DLLs directly in the root are also accepted. Loading errors are
    /// recorded instead of aborting startup.
    /// </summary>
    public void Load()
    {
        _plugins.Clear();
        _byId.Clear();
        _assemblyToPlugin.Clear();

        try
        {
            Directory.CreateDirectory(RootDirectory);
        }
        catch (Exception ex)
        {
            AddFailure("plugins", RootDirectory, ex);
            return;
        }

        foreach (var file in Directory.EnumerateFiles(RootDirectory, "*.dll")
                     .OrderBy(f => f, StringComparer.Ordinal))
            LoadAssemblySet(RootDirectory, [file], Path.GetFileNameWithoutExtension(file));

        foreach (var directory in Directory.EnumerateDirectories(RootDirectory)
                     .OrderBy(d => d, StringComparer.Ordinal))
        {
            string[] files;
            try
            {
                files = Directory.GetFiles(directory, "*.dll");
            }
            catch (Exception ex)
            {
                AddFailure(Path.GetFileName(directory), directory, ex);
                continue;
            }

            if (files.Length == 0)
                continue;

            LoadAssemblySet(directory, files, Path.GetFileName(directory));
        }
    }

    /// <summary>
    /// Invokes ConfigureServices for plugins that are enabled at startup.
    /// </summary>
    public void ConfigureServices(IServiceCollection services)
    {
        foreach (var plugin in _plugins.Where(p => p.Loaded && _stateStore.IsEnabled(p.Id)).ToArray())
        {
            try
            {
                var dataDirectory = Path.Combine(PathHelper.Base, "plugins", plugin.Id);
                Directory.CreateDirectory(dataDirectory);

                var context = new PluginContext(plugin, _configuration, _handlerRegistry,
                    Path.GetFullPath(dataDirectory));

                plugin.Instance!.ConfigureServices(services, context);
                plugin.ServicesRegistered = true;
            }
            catch (Exception ex)
            {
                plugin.ServiceError = ex;
            }
        }
    }

    /// <summary>
    /// Adds plugin assemblies to MVC so plugin controllers expose their HTTP endpoints.
    /// </summary>
    public void RegisterApplicationParts(IServiceCollection services)
    {
        var assemblies = _plugins
            .Where(p => p.Loaded && p.ServicesRegistered && p.Assembly is not null && _stateStore.IsEnabled(p.Id))
            .Select(p => p.Assembly!)
            .Distinct()
            .ToArray();

        if (assemblies.Length == 0)
            return;

        services.AddControllersWithViews().ConfigureApplicationPartManager(parts =>
        {
            var existing = parts.ApplicationParts
                .OfType<AssemblyPart>()
                .Select(p => p.Assembly)
                .ToHashSet();

            foreach (var assembly in assemblies)
                if (!existing.Contains(assembly))
                    parts.ApplicationParts.Add(new AssemblyPart(assembly));
        });
    }

    public async Task InitializeAsync(IServiceProvider services, ILogger logger, CancellationToken token)
    {
        foreach (var plugin in _plugins.Where(p =>
                     p.Loaded && p.ServicesRegistered && _stateStore.IsEnabled(p.Id)))
        {
            try
            {
                await plugin.Instance!.InitializeAsync(services, token);
            }
            catch (Exception ex)
            {
                plugin.RuntimeError = ex;
                logger.LogError(ex, "Plugin {PluginId} initialization failed.", plugin.Id);
            }
        }
    }

    public async Task ShutdownAsync(ILogger logger, CancellationToken token)
    {
        foreach (var plugin in _plugins.Where(p => p.Loaded && p.ServicesRegistered))
        {
            try
            {
                await plugin.Instance!.ShutdownAsync(token);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Plugin {PluginId} shutdown failed.", plugin.Id);
            }
        }
    }

    private void LoadAssemblySet(string directory, string[] files, string fallbackId)
    {
        var candidates = files
            .Where(f => !IsSharedAssembly(f))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToArray();

        if (candidates.Length == 0)
            return;

        var loadContext = new PluginLoadContext(PickComponent(directory, candidates));

        foreach (var file in candidates)
        {
            Assembly assembly;
            try
            {
                assembly = loadContext.LoadFromAssemblyPath(Path.GetFullPath(file));
            }
            catch (BadImageFormatException)
            {
                // Native libraries are resolved by the load context, not inspected here.
                continue;
            }
            catch (Exception ex)
            {
                AddFailure(fallbackId, directory, ex);
                continue;
            }

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(t => t is not null).Cast<Type>().ToArray();
            }
            catch (Exception ex)
            {
                AddFailure(fallbackId, directory, ex);
                continue;
            }

            foreach (var type in types)
            {
                if (type.IsAbstract || !typeof(IGZCTFPlugin).IsAssignableFrom(type))
                    continue;

                RegisterPlugin(type, assembly, loadContext, directory, file);
            }
        }
    }

    private void RegisterPlugin(
        Type type,
        Assembly assembly,
        PluginLoadContext loadContext,
        string directory,
        string assemblyPath)
    {
        try
        {
            if (Activator.CreateInstance(type) is not IGZCTFPlugin instance)
                throw new InvalidOperationException($"Could not create plugin instance of {type.FullName}.");

            var metadata = ValidateMetadata(instance.Metadata);
            if (_byId.ContainsKey(metadata.Id))
                throw new InvalidOperationException($"Duplicate plugin id '{metadata.Id}'.");

            var descriptor = new PluginDescriptor
            {
                Id = metadata.Id,
                Metadata = metadata,
                Directory = directory,
                MainAssemblyPath = assemblyPath,
                Instance = instance,
                Assembly = assembly,
                LoadContext = loadContext
            };

            _plugins.Add(descriptor);
            _byId[metadata.Id] = descriptor;
            _assemblyToPlugin[assembly] = metadata.Id;
        }
        catch (Exception ex)
        {
            AddFailure(type.Name, directory, ex);
        }
    }

    private void AddFailure(string suggestedId, string directory, Exception error)
    {
        var id = suggestedId.ToLowerInvariant();
        if (!IdPattern.IsMatch(id) || _byId.ContainsKey(id))
            id = $"invalid-{_plugins.Count + 1}";

        var descriptor = new PluginDescriptor
        {
            Id = id,
            Metadata = new PluginMetadata
            {
                Id = id,
                Name = suggestedId,
                Version = "-",
                Description = "Plugin failed to load."
            },
            Directory = directory,
            LoadError = error
        };

        _plugins.Add(descriptor);
        _byId.TryAdd(id, descriptor);
    }

    private static PluginMetadata ValidateMetadata(PluginMetadata metadata)
    {
        if (string.IsNullOrWhiteSpace(metadata.Id) || !IdPattern.IsMatch(metadata.Id))
            throw new InvalidOperationException(
                "Plugin Id must match ^[a-z0-9][a-z0-9._-]{0,63}$ (lowercase letters, digits, dots, dashes, underscores).");

        if (string.IsNullOrWhiteSpace(metadata.Name))
            throw new InvalidOperationException("Plugin Name is required.");

        return metadata;
    }

    private static bool IsSharedAssembly(string path)
    {
        var name = Path.GetFileNameWithoutExtension(path);
        return name is PluginConstants.AbstractionsAssemblyName or PluginConstants.HostAssemblyName
               || name.StartsWith("System.", StringComparison.Ordinal)
               || name.StartsWith("Microsoft.", StringComparison.Ordinal);
    }

    private static string PickComponent(string directory, string[] candidates)
    {
        var directoryName = Path.GetFileName(directory.TrimEnd(Path.DirectorySeparatorChar));
        var preferred = candidates.FirstOrDefault(f =>
            string.Equals(Path.GetFileNameWithoutExtension(f), directoryName,
                StringComparison.OrdinalIgnoreCase));

        if (preferred is not null)
            return preferred;

        var withDeps = candidates.FirstOrDefault(f =>
            File.Exists(Path.ChangeExtension(f, ".deps.json")));

        return withDeps ?? candidates[0];
    }

    private static string ResolveRoot(IConfiguration configuration)
    {
        var configured = configuration["Plugin:Directory"];
        return string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(AppContext.BaseDirectory, PluginConstants.DefaultDirectoryName)
            : Path.GetFullPath(configured, AppContext.BaseDirectory);
    }
}
