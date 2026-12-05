using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using GZCTF.Models.Internal;
using GZCTF.Services.Sso;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace GZCTF.Test.UnitTests.Sso;

/// <summary>
/// Verifies the wire format against comMonitor-Server's documented contract:
/// a { ok, data, error } envelope with camelCase fields.
/// </summary>
public sealed class SsoExchangeClientTests
{
    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public string? LastBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastBody = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return respond(request);
        }
    }

    private sealed class StubFactory(HttpMessageHandler handler) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
    }

    private static SsoExchangeClient CreateClient(StubHandler handler, SsoConfig? config = null) =>
        new(new StubFactory(handler),
            new OptionsSnapshotStub<SsoConfig>(config ?? new SsoConfig
            {
                ServerUrl = "https://monitor.example.edu",
                PlatformKey = "test-key"
            }),
            NullLogger<SsoExchangeClient>.Instance);

    private static HttpResponseMessage Json(HttpStatusCode status, string body) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task UnwrapsEnvelopeAndSendsCamelCaseBodyWithHeaders()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, """
            {
              "ok": true,
              "data": {
                "contestId": "c-1",
                "contestantId": "k-1",
                "displayName": "张三",
                "seatNo": "A-12",
                "deviceId": "d-1",
                "issuedAt": "2026-12-05T09:30:12.345Z"
              },
              "requestId": "r-1",
              "serverTime": "2026-12-05T09:30:12.346Z"
            }
            """));

        var result = await CreateClient(handler).ExchangeAsync("the-code", "d-1");

        Assert.True(result.Succeeded, result.ErrorMessage);
        Assert.Equal("k-1", result.Identity!.ContestantId);
        Assert.Equal("c-1", result.Identity.ContestId);
        Assert.Equal("A-12", result.Identity.SeatNo);

        Assert.Equal("https://monitor.example.edu/api/v1/auth/platform/exchange",
            handler.LastRequest!.RequestUri!.ToString());
        Assert.Equal("test-key", handler.LastRequest.Headers.GetValues("X-Platform-Key").Single());
        Assert.Equal("1", handler.LastRequest.Headers.GetValues("X-Protocol-Version").Single());

        using var body = JsonDocument.Parse(handler.LastBody!);
        Assert.Equal("the-code", body.RootElement.GetProperty("code").GetString());
        Assert.Equal("d-1", body.RootElement.GetProperty("deviceId").GetString());
    }

    [Fact]
    public async Task SurfacesErrorCodeFromEnvelope()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.BadRequest, """
            { "ok": false, "error": { "code": "invalid_grant", "message": "Platform code belongs to another device" } }
            """));

        var result = await CreateClient(handler).ExchangeAsync("the-code", "d-1");

        Assert.False(result.Succeeded);
        Assert.Equal("invalid_grant", result.ErrorCode);
        Assert.Equal("Platform code belongs to another device", result.ErrorMessage);
    }

    [Fact]
    public async Task RejectsSuccessEnvelopeWithoutIdentity()
    {
        var handler = new StubHandler(_ => Json(HttpStatusCode.OK, """{ "ok": true, "data": null }"""));

        var result = await CreateClient(handler).ExchangeAsync("the-code", "d-1");

        Assert.False(result.Succeeded);
        Assert.Equal("invalid_response", result.ErrorCode);
    }

    [Fact]
    public async Task FailsWhenNotConfiguredWithoutCallingServer()
    {
        var handler = new StubHandler(_ => throw new InvalidOperationException("must not be called"));

        var result = await CreateClient(handler, new SsoConfig { ServerUrl = "", PlatformKey = "" })
            .ExchangeAsync("the-code", "d-1");

        Assert.False(result.Succeeded);
        Assert.Equal("sso_not_configured", result.ErrorCode);
        Assert.Null(handler.LastRequest);
    }

    private sealed class OptionsSnapshotStub<T>(T value) : IOptionsSnapshot<T> where T : class
    {
        public T Value => value;
        public T Get(string? name) => value;
    }
}
