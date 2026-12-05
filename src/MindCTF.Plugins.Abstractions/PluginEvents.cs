namespace MindCTF.Plugins;

/// <summary>
/// Base type for events published to plugins.
/// </summary>
public abstract record PluginEvent
{
    /// <summary>
    /// Time the event was created.
    /// </summary>
    public DateTimeOffset OccurredAtUtc { get; init; } = DateTimeOffset.UtcNow;
}

/// <summary>
/// Published after a flag submission has been checked, whether it was accepted or not.
/// </summary>
public sealed record SubmissionCheckedEvent : PluginEvent
{
    public required int SubmissionId { get; init; }
    public required int GameId { get; init; }
    public string GameTitle { get; init; } = string.Empty;
    public required int TeamId { get; init; }
    public string TeamName { get; init; } = string.Empty;
    public Guid? UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public required int ChallengeId { get; init; }
    public string ChallengeTitle { get; init; } = string.Empty;
    public required string Answer { get; init; }
    /// <summary>Answer result name, for example <c>Accepted</c> or <c>WrongAnswer</c>.</summary>
    public required string Result { get; init; }
    public bool Accepted { get; init; }
    public DateTimeOffset SubmitTimeUtc { get; init; }
}

/// <summary>
/// Published when a team solves a challenge.
/// </summary>
public sealed record ChallengeSolvedEvent : PluginEvent
{
    public required int SubmissionId { get; init; }
    public required int GameId { get; init; }
    public string GameTitle { get; init; } = string.Empty;
    public required int TeamId { get; init; }
    public string TeamName { get; init; } = string.Empty;
    public Guid? UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public required int ChallengeId { get; init; }
    public string ChallengeTitle { get; init; } = string.Empty;
    public DateTimeOffset SubmitTimeUtc { get; init; }
}

/// <summary>
/// Published when a new user account is created.
/// </summary>
public sealed record UserRegisteredEvent : PluginEvent
{
    public required Guid UserId { get; init; }
    public string UserName { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public DateTimeOffset RegisteredAtUtc { get; init; } = DateTimeOffset.UtcNow;
}
