using MindCTF.Plugins;

namespace GZCTF.Services.Plugin;

/// <summary>
/// Dispatches host events to plugin handlers. A failing plugin is logged and never
/// affects flag checking or registration.
/// </summary>
internal sealed class PluginEventBus(
    IServiceScopeFactory scopeFactory,
    PluginHandlerRegistry handlerRegistry,
    PluginStateStore stateStore,
    ILogger<PluginEventBus> logger) : IPluginEventBus
{
    public async Task PublishAsync<TEvent>(TEvent pluginEvent, CancellationToken cancellationToken = default)
        where TEvent : PluginEvent
    {
        foreach (var registration in handlerRegistry.Snapshot())
        {
            if (!stateStore.IsEnabled(registration.PluginId))
                continue;

            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                await using var scope = scopeFactory.CreateAsyncScope();
                var handler = registration.Factory(scope.ServiceProvider);
                await DispatchAsync(handler, pluginEvent, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Plugin {PluginId} failed to handle {EventType}.",
                    registration.PluginId, typeof(TEvent).Name);
            }
        }
    }

    private static Task DispatchAsync(
        IPluginEventHandler handler,
        PluginEvent pluginEvent,
        CancellationToken cancellationToken) =>
        pluginEvent switch
        {
            SubmissionCheckedEvent e => handler.OnSubmissionCheckedAsync(e, cancellationToken),
            ChallengeSolvedEvent e => handler.OnChallengeSolvedAsync(e, cancellationToken),
            UserRegisteredEvent e => handler.OnUserRegisteredAsync(e, cancellationToken),
            _ => Task.CompletedTask
        };
}
