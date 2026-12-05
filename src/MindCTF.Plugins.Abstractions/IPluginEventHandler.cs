namespace MindCTF.Plugins;

/// <summary>
/// Receives host events. Implement only the callbacks you need; the rest are no-ops.
/// </summary>
public interface IPluginEventHandler
{
    Task OnSubmissionCheckedAsync(SubmissionCheckedEvent pluginEvent, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    Task OnChallengeSolvedAsync(ChallengeSolvedEvent pluginEvent, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;

    Task OnUserRegisteredAsync(UserRegisteredEvent pluginEvent, CancellationToken cancellationToken = default) =>
        Task.CompletedTask;
}
