namespace MindCTF.Plugins;

/// <summary>
/// Host service that dispatches events to the handlers of enabled plugins.
/// </summary>
public interface IPluginEventBus
{
    /// <summary>
    /// Publishes an event to every enabled plugin handler. Handler failures are logged and
    /// never propagated to the caller.
    /// </summary>
    Task PublishAsync<TEvent>(TEvent pluginEvent, CancellationToken cancellationToken = default)
        where TEvent : PluginEvent;
}
