using MindCTF.Plugins;

namespace GZCTF.Services.Plugin;

internal sealed record PluginHandlerRegistration(
    string PluginId,
    Func<IServiceProvider, IPluginEventHandler> Factory);

/// <summary>
/// Collects event handler registrations while plugins configure themselves. The host
/// cannot resolve handlers from DI at that point, so factories are stored for later.
/// </summary>
internal sealed class PluginHandlerRegistry
{
    private readonly object _lock = new();
    private readonly List<PluginHandlerRegistration> _handlers = [];

    public void Add(PluginHandlerRegistration registration)
    {
        lock (_lock)
            _handlers.Add(registration);
    }

    public IReadOnlyList<PluginHandlerRegistration> Snapshot()
    {
        lock (_lock)
            return _handlers.ToArray();
    }
}
