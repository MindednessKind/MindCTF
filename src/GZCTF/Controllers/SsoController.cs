using GZCTF.Middlewares;
using GZCTF.Models.Request.Account;
using GZCTF.Services.Sso;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace GZCTF.Controllers;

/// <summary>
/// comMonitor single sign-on entry points
/// </summary>
/// <remarks>
/// The comMonitor agent opens a one-time platform entry URL of the form
/// <c>/sso/entry?code=...&amp;deviceId=...</c>. This controller verifies that link with
/// comMonitor-Server, resolves or creates the platform account, and signs the user in.
/// </remarks>
[ApiController]
[Route("sso")]
[Produces(System.Net.Mime.MediaTypeNames.Application.Json)]
public class SsoController(
    ISsoExchangeClient exchangeClient,
    ISsoAccountService accountService,
    ISsoEntryTicketService ticketService,
    SignInManager<UserInfo> signInManager,
    IOptionsSnapshot<Models.Internal.SsoConfig> ssoConfig,
    ILogger<SsoController> logger,
    IStringLocalizer<Program> localizer) : ControllerBase
{
    public const string EntryCookieName = "GZCTF_SSO_ENTRY";

    /// <summary>
    /// Start a sign-in from a comMonitor platform entry link.
    /// </summary>
    /// <remarks>
    /// This is the route configured in comMonitor-Server's <c>PLATFORM_LAUNCH_URL</c>, for
    /// example <c>https://ctf.example.edu/sso/comonitor</c>. Stores a one-time nonce cookie
    /// and redirects to the confirmation page, so a replayed or prefetched link cannot
    /// silently create a session.
    /// </remarks>
    /// <response code="302">Redirect to the confirmation page</response>
    /// <response code="400">Missing or invalid parameters</response>
    [HttpGet("comonitor")]
    [HttpGet("entry")]
    [EnableRateLimiting(nameof(RateLimiter.LimitPolicy.Register))]
    public async Task<IActionResult> Entry([FromQuery] string? code, [FromQuery] string? deviceId,
        CancellationToken token = default)
    {
        if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(deviceId))
            return Redirect("/sso/failed?reason=missing_parameters");

        if (string.IsNullOrWhiteSpace(ssoConfig.Value.ServerUrl))
            return Redirect("/sso/failed?reason=not_configured");

        var remoteIp = HttpContext.Connection.RemoteIpAddress ?? System.Net.IPAddress.Any;
        var (nonce, _) = await ticketService.CreateAsync(code, deviceId, remoteIp, token);

        Response.Cookies.Append(EntryCookieName, nonce, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            Path = "/sso",
            MaxAge = TimeSpan.FromSeconds(ssoConfig.Value.EntryTicketLifetimeSeconds)
        });

        return Redirect("/sso");
    }

    /// <summary>
    /// Complete a sign-in using the pending entry ticket.
    /// </summary>
    /// <remarks>
    /// Called by the confirmation page after the user presses the sign-in button.
    /// Consumes the ticket, verifies the link with comMonitor, then signs in.
    /// </remarks>
    /// <response code="200">Signed in</response>
    /// <response code="400">The ticket is missing, expired or already used</response>
    /// <response code="403">comMonitor rejected the identity</response>
    [HttpPost("exchange")]
    [EnableRateLimiting(nameof(RateLimiter.LimitPolicy.Register))]
    public async Task<IActionResult> Exchange(CancellationToken token = default)
    {
        var nonce = Request.Cookies[EntryCookieName];
        if (string.IsNullOrWhiteSpace(nonce))
            return BadRequest(new RequestResponse(localizer["Sso_EntryExpired"]));

        var ticket = await ticketService.FindAsync(nonce, token);
        if (ticket is null)
            return BadRequest(new RequestResponse(localizer["Sso_EntryExpired"]));

        if (ticket.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            return BadRequest(new RequestResponse(localizer["Sso_EntryExpired"]));

        // Single-use: only one request may proceed with this ticket.
        if (!await ticketService.ConsumeAsync(ticket, token))
            return BadRequest(new RequestResponse(localizer["Sso_EntryExpired"]));

        Response.Cookies.Delete(EntryCookieName, new CookieOptions { Path = "/sso" });

        var exchange = await exchangeClient.ExchangeAsync(ticket.PlatformCode, ticket.DeviceId, token);
        if (!exchange.Succeeded)
        {
            logger.LogWarning("SSO exchange failed for device {DeviceId}: {Code} {Message}",
                ticket.DeviceId, exchange.ErrorCode, exchange.ErrorMessage);
            return StatusCode(StatusCodes.Status403Forbidden,
                new RequestResponse(exchange.ErrorMessage ?? localizer["Sso_ExchangeFailed"]));
        }

        var account = await accountService.ResolveUserAsync(exchange.Identity!, token);
        if (!account.Succeeded)
        {
            logger.LogWarning("SSO account resolution failed for {ContestantId}: {Code}",
                exchange.Identity!.ContestantId, account.ErrorCode);
            return StatusCode(StatusCodes.Status403Forbidden,
                new RequestResponse(account.ErrorMessage ?? localizer["Sso_AccountFailed"]));
        }

        var user = account.User!;
        user.UpdateByHttpContext(HttpContext);
        await signInManager.SignInAsync(user, isPersistent: true);

        logger.Log(StaticLocalizer[nameof(Resources.Program.Account_UserLogined)], user, TaskStatus.Success,
            LogLevel.Information);

        return Ok(new SsoLoginResult
        {
            UserId = user.Id,
            UserName = user.UserName,
            DisplayName = exchange.Identity!.DisplayName,
            SeatNo = exchange.Identity.SeatNo,
            ContestId = exchange.Identity.ContestId,
            Created = account.Created
        });
    }

    /// <summary>
    /// Describe the pending entry ticket, if any, for the confirmation page.
    /// </summary>
    /// <response code="200">Ticket state</response>
    [HttpGet("status")]
    public async Task<IActionResult> Status(CancellationToken token = default)
    {
        var nonce = Request.Cookies[EntryCookieName];
        if (string.IsNullOrWhiteSpace(nonce))
            return Ok(new SsoEntryStatus { Pending = false });

        var ticket = await ticketService.FindAsync(nonce, token);
        if (ticket is null || ticket.ExpiresAtUtc <= DateTimeOffset.UtcNow)
            return Ok(new SsoEntryStatus { Pending = false });

        return Ok(new SsoEntryStatus
        {
            Pending = true,
            ExpiresAt = ticket.ExpiresAtUtc.ToUnixTimeSeconds(),
            DeviceId = ticket.DeviceId
        });
    }
}

public sealed class SsoLoginResult
{
    public Guid UserId { get; set; }
    public string? UserName { get; set; }
    public string? DisplayName { get; set; }
    public string? SeatNo { get; set; }
    public string? ContestId { get; set; }
    public bool Created { get; set; }
}

public sealed class SsoEntryStatus
{
    public bool Pending { get; set; }
    public long? ExpiresAt { get; set; }
    public string? DeviceId { get; set; }
}
