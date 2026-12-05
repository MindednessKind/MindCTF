using System.Net;
using System.Text;
using System.Text.Json;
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
/// comMonitor-Server wraps every response in an envelope:
/// <c>{ "ok": true, "data": {...}, "requestId": ..., "serverTime": ... }</c> on success,
/// and <c>{ "ok": false, "error": { "code": ..., "message": ... } }</c> on failure.
/// </summary>
public sealed class ApiEnvelope<T>
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("data")]
    public T? Data { get; set; }

    [JsonPropertyName("error")]
    public ApiErrorBody? Error { get; set; }

    [JsonPropertyName("requestId")]
    public string? RequestId { get; set; }
}

public sealed class ApiErrorBody
{
    [JsonPropertyName("code")]
    public string? Code { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }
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
                // The contract uses camelCase field names: { "code": ..., "deviceId": ... }.
                Content = new StringContent(
                    JsonSerializer.Serialize(new PlatformExchangeRequest { Code = code, DeviceId = deviceId },
                        JsonOptions),
                    Encoding.UTF8, "application/json")
            };
            request.Headers.Add("X-Platform-Key", config.PlatformKey);
            request.Headers.Add("X-Protocol-Version", "1");

            using var response = await client.SendAsync(request, token);
            var body = await response.Content.ReadAsStringAsync(token);

            ApiEnvelope<PlatformExchangeResponse>? envelope = null;
            try
            {
                envelope = JsonSerializer.Deserialize<ApiEnvelope<PlatformExchangeResponse>>(body,
                    JsonOptions);
            }
            catch (JsonException)
            {
                // Fall through to the status-code handling below.
            }

            if (!response.IsSuccessStatusCode || envelope is null || !envelope.Ok)
            {
                var errorCode = envelope?.Error?.Code ?? "exchange_rejected";
                var errorMessage = envelope?.Error?.Message
                                   ?? $"comMonitor rejected the entry link ({(int)response.StatusCode}).";

                logger.LogWarning("comMonitor platform exchange failed: {Status} {Code} {Message}",
                    (int)response.StatusCode, errorCode, errorMessage);

                return SsoExchangeResult.Fail(errorCode, errorMessage);
            }

            var identity = envelope.Data;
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

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
}
