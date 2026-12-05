using System.Security.Cryptography;
using GZCTF.Models.Data;
using GZCTF.Models.Internal;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace GZCTF.Services.Sso;

/// <summary>
/// Issues and consumes short-lived, single-use entry tickets that bind a browser to
/// the comMonitor platform code it arrived with.
/// </summary>
public interface ISsoEntryTicketService
{
    /// <summary>
    /// Creates a ticket for the given platform code and device, and returns the nonce
    /// to store in the browser cookie.
    /// </summary>
    Task<(string Nonce, SsoEntryTicket Ticket)> CreateAsync(string platformCode, string deviceId,
        System.Net.IPAddress remoteIp, CancellationToken token = default);

    /// <summary>
    /// Loads a valid, unconsumed ticket for the nonce, or null.
    /// </summary>
    Task<SsoEntryTicket?> FindAsync(string nonce, CancellationToken token = default);

    /// <summary>
    /// Marks the ticket consumed. Returns false when another request consumed it first.
    /// </summary>
    Task<bool> ConsumeAsync(SsoEntryTicket ticket, CancellationToken token = default);

    /// <summary>
    /// Removes expired tickets.
    /// </summary>
    Task<int> PurgeExpiredAsync(CancellationToken token = default);
}

public sealed class SsoEntryTicketService(
    AppDbContext context,
    IOptionsSnapshot<SsoConfig> ssoConfig) : ISsoEntryTicketService
{
    public async Task<(string Nonce, SsoEntryTicket Ticket)> CreateAsync(string platformCode, string deviceId,
        System.Net.IPAddress remoteIp, CancellationToken token = default)
    {
        var nonce = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24));
        var now = DateTimeOffset.UtcNow;
        var lifetime = TimeSpan.FromSeconds(ssoConfig.Value.EntryTicketLifetimeSeconds);

        var ticket = new SsoEntryTicket
        {
            Nonce = nonce,
            PlatformCode = platformCode,
            DeviceId = deviceId,
            CreatedFrom = remoteIp,
            CreatedAtUtc = now,
            ExpiresAtUtc = now.Add(lifetime)
        };

        context.SsoEntryTickets.Add(ticket);
        await context.SaveChangesAsync(token);

        return (nonce, ticket);
    }

    public Task<SsoEntryTicket?> FindAsync(string nonce, CancellationToken token = default) =>
        context.SsoEntryTickets
            .AsNoTracking()
            .SingleOrDefaultAsync(t => t.Nonce == nonce && t.ConsumedAtUtc == null, token);

    public async Task<bool> ConsumeAsync(SsoEntryTicket ticket, CancellationToken token = default)
    {
        // Conditional update: only the first caller flips ConsumedAtUtc.
        var now = DateTimeOffset.UtcNow;
        var affected = await context.SsoEntryTickets
            .Where(t => t.Id == ticket.Id && t.ConsumedAtUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.ConsumedAtUtc, now), token);

        return affected == 1;
    }

    public Task<int> PurgeExpiredAsync(CancellationToken token = default)
    {
        var now = DateTimeOffset.UtcNow;
        return context.SsoEntryTickets
            .Where(t => t.ExpiresAtUtc < now)
            .ExecuteDeleteAsync(token);
    }
}
