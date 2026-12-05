using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using GZCTF.Models.Internal;
using Microsoft.Extensions.Options;

namespace GZCTF.Services.Sso;

/// <summary>
/// Request sent to comMonitor-Server's platform exchange endpoint.
/// </summary>
public sealed class PlatformExchangeRequest
{
    public required string Code { get; init; }
    public required string DeviceId { get; init; }
}

/// <summary>
/// Successful response from comMonitor-Server's platform exchange endpoint.
/// </summary>
public sealed class PlatformExchangeResponse
{
    [JsonPropertyName("contestId")]
    public string ContestId { get; set; } = string.Empty;

    [JsonPropertyName("contestantId")]
    public string ContestantId { get; set; } = string.Empty;

    [JsonPropertyName("displayName")]
    public string DisplayName { get; set; } = string.Empty;

    [JsonPropertyName("seatNo")]
    public string? SeatNo { get; set; }

    [JsonPropertyName("deviceId")]
    public string DeviceId { get; set; } = string.Empty;

    [JsonPropertyName("issuedAt")]
    public string? IssuedAt { get; set; }
}

/// <summary>
/// Outcome of an exchange attempt.
/// </summary>
public sealed record SsoExchangeResult(PlatformExchangeResponse? Identity, string? ErrorCode, string? ErrorMessage)
{
    public bool Succeeded => Identity is not null;

    public static SsoExchangeResult Fail(string code, string message) => new(null, code, message);
}

/// <summary>
/// Talks to comMonitor-Server to verify a one-time platform entry link.
/// </summary>
public interface ISsoExchangeClient
{
    Task<SsoExchangeResult> ExchangeAsync(string code, string deviceId, CancellationToken token = default);
}

public sealed class SsoExchangeClient(
    IHttpClientFactory httpClientFactory,
    IOptionsSnapshot<SsoConfig> ssoConfig,
    ILogger<SsoExchangeClient> logger) : ISsoExchangeClient
{
    public const string HttpClientName = "comMonitorSso";

    public async Task<SsoExchangeResult> ExchangeAsync(string code, string deviceId,
        CancellationToken token = default)
    {
        var config = ssoConfig.Value;

        if (string.IsNullOrWhiteSpace(config.ServerUrl))
            return SsoExchangeResult.Fail("sso_not_configured", "SSO server URL is not configured.");

        if (string.IsNullOrWhiteSpace(config.PlatformKey))
            return SsoExchangeResult.Fail("sso_not_configured", "SSO platform key is not configured.");

        var endpoint = new Uri(new Uri(config.ServerUrl.TrimEnd('/') + "/"), "api/v1/auth/platform/exchange");

        try
        {
            var client = httpClientFactory.CreateClient(HttpClientName);
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
            {
                Content = JsonContent.Create(new PlatformExchangeRequest { Code = code, DeviceId = deviceId })
            };
            request.Headers.Add("X-Platform-Key", config.PlatformKey);

            using var response = await client.SendAsync(request, token);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(token);
                logger.LogWarning("comMonitor platform exchange failed with {Status}: {Body}",
                    (int)response.StatusCode, Truncate(body));
                return SsoExchangeResult.Fail("exchange_rejected",
                    $"comMonitor rejected the entry link ({(int)response.StatusCode}).");
            }

            var identity = await response.Content.ReadFromJsonAsync<PlatformExchangeResponse>(token);
            if (identity is null || string.IsNullOrWhiteSpace(identity.ContestantId))
                return SsoExchangeResult.Fail("invalid_response", "comMonitor returned an empty identity.");

            return new SsoExchangeResult(identity, null, null);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogErrorMessage(ex);
            return SsoExchangeResult.Fail("exchange_unavailable", "comMonitor is unreachable.");
        }
    }

    private static string Truncate(string value) =>
        value.Length <= 512 ? value : value[..512] + "...";
}
