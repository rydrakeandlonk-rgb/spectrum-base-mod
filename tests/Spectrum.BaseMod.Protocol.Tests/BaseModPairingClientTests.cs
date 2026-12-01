using System.Net;
using System.Text;
using System.Text.Json;
using Spectrum.BaseMod.Protocol;
using Xunit;

namespace Spectrum.BaseMod.Protocol.Tests;

public sealed class BaseModAuthorizationClientTests
{
    [Fact]
    public async Task AuthorizeAsyncStartsRequestOpensControlCenterAndRetrievesOneTimeCredential()
    {
        var pollCount = 0;
        string? installationId = null;
        var handler = new StubHandler(async request =>
        {
            if (request.RequestUri!.AbsolutePath == "/pair/base-mod/start")
            {
                using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
                installationId = body.RootElement.GetProperty("installation_id").GetString();
                return Json(HttpStatusCode.Created, new
                {
                    success = true,
                    game_id = "demo-game",
                    installation_id = installationId,
                    pairing_code = "ABCDEFG2",
                    expires_at = DateTimeOffset.UtcNow.AddMinutes(10).ToString("O"),
                    connect_url = "wss://spectrum-game-mods.example/connect/base-mod/" + installationId
                });
            }

            pollCount++;
            if (pollCount == 1)
                return Json(HttpStatusCode.Accepted, new { ok = true, status = "pending" });

            return Json(HttpStatusCode.OK, new
            {
                ok = true,
                status = "paired",
                installation_id = installationId,
                broadcaster_user_id = "123456",
                credential = "sbm_" + new string('a', 64)
            });
        });

        using var client = new HttpClient(handler);
        var authorizationClient = new BaseModAuthorizationClient(
            client,
            new Uri("https://spectrum-game-mods.example/"),
            TimeSpan.FromMilliseconds(250));
        Uri? authorizationUri = null;

        var paired = await authorizationClient.AuthorizeAsync(
            "demo-game",
            "0.1.0",
            uri => authorizationUri = uri);

        Assert.NotNull(authorizationUri);
        Assert.Equal("spectrum-control-center.rydrakeandlonk.workers.dev", authorizationUri!.Host);
        Assert.Equal("/mod-connect/authorize", authorizationUri.AbsolutePath);
        Assert.Equal("ABCDEFG2", System.Web.HttpUtility.ParseQueryString(authorizationUri.Query)["pairing_code"]);
        Assert.Equal(installationId, paired.Context.InstallationId);
        Assert.Equal("123456", paired.Context.BroadcasterUserId);
        Assert.Equal("demo-game", paired.Context.GameId);
        Assert.Equal("sbm_" + new string('a', 64), paired.Credential);
        Assert.Equal("wss", paired.ConnectUri.Scheme);
        Assert.Equal(2, pollCount);
    }

    [Fact]
    public async Task AuthorizeAsyncHonoursRateLimitRetryAfterInsteadOfFailing()
    {
        var pollCount = 0;
        string? installationId = null;
        var handler = new StubHandler(async request =>
        {
            if (request.RequestUri!.AbsolutePath == "/pair/base-mod/start")
            {
                using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
                installationId = body.RootElement.GetProperty("installation_id").GetString();
                return Json(HttpStatusCode.Created, new
                {
                    installation_id = installationId,
                    pairing_code = "ABCDEFG2",
                    expires_at = DateTimeOffset.UtcNow.AddMinutes(10).ToString("O"),
                    connect_url = "wss://spectrum-game-mods.example/connect/base-mod/" + installationId
                });
            }

            pollCount++;
            if (pollCount == 1)
            {
                var limited = Json(HttpStatusCode.TooManyRequests, new { error = "Slow down." });
                limited.Headers.RetryAfter = new System.Net.Http.Headers.RetryConditionHeaderValue(TimeSpan.FromSeconds(1));
                return limited;
            }
            if (pollCount == 2)
                return Json(HttpStatusCode.Accepted, new { status = "pending" });
            return Json(HttpStatusCode.OK, new
            {
                status = "paired",
                installation_id = installationId,
                broadcaster_user_id = "123456",
                credential = "sbm_" + new string('b', 64)
            });
        });

        using var client = new HttpClient(handler);
        var authorizationClient = new BaseModAuthorizationClient(
            client,
            new Uri("https://spectrum-game-mods.example/"),
            TimeSpan.FromMilliseconds(250));

        var result = await authorizationClient.AuthorizeAsync("demo-game", "0.1.0", _ => { });

        Assert.Equal("123456", result.Context.BroadcasterUserId);
        Assert.Equal(3, pollCount);
    }

    [Fact]
    public async Task AuthorizeAsyncRejectsAnInstallationIdentityMismatch()
    {
        var handler = new StubHandler(async request =>
        {
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());
            var id = body.RootElement.GetProperty("installation_id").GetString();
            return Json(HttpStatusCode.Created, new
            {
                success = true,
                installation_id = Guid.NewGuid().ToString("D"),
                pairing_code = "ABCDEFG2",
                expires_at = DateTimeOffset.UtcNow.AddMinutes(10).ToString("O"),
                connect_url = "wss://spectrum-game-mods.example/connect/base-mod/" + id
            });
        });
        using var client = new HttpClient(handler);
        var authorizationClient = new BaseModAuthorizationClient(client, new Uri("https://spectrum-game-mods.example/"));
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            authorizationClient.AuthorizeAsync("demo-game", "0.1.0", _ => { }));
    }

    private static HttpResponseMessage Json(HttpStatusCode status, object value) =>
        new(status)
        {
            Content = new StringContent(JsonSerializer.Serialize(value), Encoding.UTF8, "application/json")
        };

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, Task<HttpResponseMessage>> _send;

        public StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) => _send = send;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => _send(request);
    }
}
