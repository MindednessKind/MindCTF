using System.Security.Cryptography;
using System.Text;
using GZCTF.Models;
using GZCTF.Models.Data;
using GZCTF.Models.Internal;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GZCTF.Services.Sso;

/// <summary>
/// Creates or updates the platform account for a verified comMonitor identity and
/// binds it to the SSO subject.
/// </summary>
public interface ISsoAccountService
{
    /// <summary>
    /// Returns the user bound to <paramref name="identity" />, creating one when the
    /// contestant is allowed to sign in.
    /// </summary>
    Task<SsoAccountResult> ResolveUserAsync(PlatformExchangeResponse identity, CancellationToken token = default);
}

public sealed record SsoAccountResult(UserInfo? User, bool Created, string? ErrorCode, string? ErrorMessage)
{
    public bool Succeeded => User is not null;

    public static SsoAccountResult Fail(string code, string message) => new(null, false, code, message);
}

public sealed class SsoAccountService(
    AppDbContext context,
    UserManager<UserInfo> userManager,
    IOptionsSnapshot<SsoConfig> ssoConfig,
    ILogger<SsoAccountService> logger) : ISsoAccountService
{
    public async Task<SsoAccountResult> ResolveUserAsync(PlatformExchangeResponse identity,
        CancellationToken token = default)
    {
        var config = ssoConfig.Value;

        if (!string.IsNullOrWhiteSpace(config.ExpectedContestId)
            && !string.Equals(config.ExpectedContestId, identity.ContestId, StringComparison.Ordinal))
            return SsoAccountResult.Fail("contest_mismatch", "This contestant belongs to another contest.");

        if (!IsContestantAllowed(config.AllowedContestants, identity.ContestantId))
            return SsoAccountResult.Fail("not_allowlisted", "This contestant is not allowed to sign in.");

        var subject = identity.ContestantId;
        var binding = await context.UserSsoBindings
            .Include(b => b.User)
            .SingleOrDefaultAsync(b => b.SsoSubject == subject, token);

        var now = DateTimeOffset.UtcNow;

        if (binding is not null)
        {
            var existing = binding.User ?? await userManager.FindByIdAsync(binding.UserId.ToString());

            if (existing is null)
                return SsoAccountResult.Fail("account_missing", "The bound account no longer exists.");

            if (existing.Role == Role.Banned)
                return SsoAccountResult.Fail("account_banned", "This account has been banned.");

            binding.DisplayName = identity.DisplayName;
            binding.SeatNo = identity.SeatNo;
            binding.DeviceId = identity.DeviceId;
            binding.ContestId = identity.ContestId;
            binding.LastLoginAtUtc = now;
            existing.LastSignedInUtc = now;
            await context.SaveChangesAsync(token);

            return new SsoAccountResult(existing, false, null, null);
        }

        var user = new UserInfo
        {
            UserName = await GenerateUserNameAsync(identity, token),
            Email = BuildPlaceholderEmail(subject),
            RealName = identity.DisplayName,
            StdNumber = identity.SeatNo ?? string.Empty,
            Role = Role.User,
            EmailConfirmed = true,
            RegisterTimeUtc = now,
            LastSignedInUtc = now
        };

        // SSO accounts never use a password. A random, discarded secret satisfies the
        // identity store without creating a usable credential.
        var password = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var created = await userManager.CreateAsync(user, password);

        if (!created.Succeeded)
        {
            logger.LogWarning("Failed to create SSO account for {Subject}: {Errors}", subject,
                string.Join("; ", created.Errors.Select(e => e.Description)));
            return SsoAccountResult.Fail("account_create_failed", "Could not create the account.");
        }

        context.UserSsoBindings.Add(new UserSsoBinding
        {
            SsoSubject = subject,
            ContestId = identity.ContestId,
            DeviceId = identity.DeviceId,
            DisplayName = identity.DisplayName,
            SeatNo = identity.SeatNo,
            UserId = user.Id,
            CreatedAtUtc = now,
            LastLoginAtUtc = now
        });
        await context.SaveChangesAsync(token);

        return new SsoAccountResult(user, true, null, null);
    }

    /// <summary>
    /// Whether the contestant passes the allow-list. An empty list allows everyone.
    /// </summary>
    public static bool IsContestantAllowed(string? allowList, string contestantId)
    {
        if (string.IsNullOrWhiteSpace(allowList))
            return true;

        return allowList
            .Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(entry => string.Equals(entry, contestantId, StringComparison.Ordinal));
    }

    private async Task<string> GenerateUserNameAsync(PlatformExchangeResponse identity, CancellationToken token)
    {
        // Prefer the reported display name, but user names are unique and length-limited.
        var baseName = SanitizeUserName(identity.DisplayName);
        const int max = Limits.MaxUserNameLength;

        if (baseName.Length == 0)
            baseName = "player";

        if (baseName.Length > max)
            baseName = baseName[..max];

        if (await userManager.FindByNameAsync(baseName) is null)
            return baseName;

        // Fall back to a stable suffix derived from the contestant ID.
        var suffix = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity.ContestantId)))[..6];
        var stem = baseName[..Math.Min(baseName.Length, max - suffix.Length - 1)];
        var candidate = $"{stem}_{suffix}";
        var attempt = candidate;
        var index = 2;

        while (await userManager.FindByNameAsync(attempt) is not null && index < 100)
        {
            var tail = $"_{suffix}{index}";
            attempt = $"{baseName[..Math.Min(baseName.Length, max - tail.Length)]}{tail}";
            index++;
        }

        return attempt;
    }

    private static string SanitizeUserName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return string.Empty;

        var builder = new StringBuilder(value.Length);
        foreach (var ch in value.Trim())
        {
            if (char.IsLetterOrDigit(ch) || ch is '_' or '-' or '.')
                builder.Append(ch);
            else if (char.IsWhiteSpace(ch))
                builder.Append('_');
        }

        return builder.ToString().Trim('_', '.', '-');
    }

    /// <summary>
    /// Builds a deterministic, non-deliverable email so the identity store has a unique
    /// value. The local part cannot contain the reserved SSO subject verbatim.
    /// </summary>
    private static string BuildPlaceholderEmail(string subject) =>
        $"{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(subject)))[..24]}@sso.invalid";
}
