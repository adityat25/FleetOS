using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FleetOS.Infrastructure.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static FleetOS.API.Tests.AuthenticationTests;

namespace FleetOS.API.Tests;

public sealed class StaffSessionTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ConfiguredRefreshRouteRespectsIdleAndAbsoluteTimeouts(bool extendOnActivity)
    {
        const string refreshUrl = "/api/auth/session/renew";
        const string email = "session-admin@example.test";
        var password = $"Fleet!{Guid.NewGuid():N}9a";
        var clock = new TestClock();
        await using var testHost = new FleetApiTestHost(new Dictionary<string, string?>
        {
            ["Auth:Session:RefreshUrl"] = refreshUrl,
            ["Auth:Session:IdleTimeout"] = "00:00:30",
            ["Auth:Session:AbsoluteTimeout"] = "00:01:00",
            ["Auth:Session:AccessTokenLifetime"] = "00:00:45",
            ["Auth:Session:ExtendOnActivity"] = extendOnActivity.ToString()
        }, clock);
        try
        {
            using var browser = testHost.CreateHttpsClient();
            using var api = testHost.CreateHttpsClient(handleCookies: false);
            await using (var scope = testHost.Services.CreateAsyncScope())
            {
                var accounts = scope.ServiceProvider.GetRequiredService<StaffAccounts>();
                Assert.True((await accounts.BootstrapAdminAsync(email, password, CancellationToken.None)).Succeeded);
            }

            var login = await LoginAsync(browser, email, password);
            api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
            var config = await ReadJsonAsync(await browser.GetAsync("/api/auth/csrf"));
            Assert.Equal(refreshUrl, config.GetProperty("refreshUrl").GetString());
            Assert.Equal(HttpStatusCode.NotFound, (await browser.PostAsync("/api/auth/refresh", null)).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await browser.PostAsync(refreshUrl, null)).StatusCode);

            using var invalidBearer = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
            invalidBearer.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "invalid");
            Assert.Equal(HttpStatusCode.Unauthorized, (await browser.SendAsync(invalidBearer)).StatusCode);

            clock.Advance(TimeSpan.FromSeconds(20));
            var staff = await ReadJsonAsync(await api.GetAsync("/api/auth/me"));
            using var update = await api.PutAsJsonAsync($"/api/staff/{staff.GetProperty("id").GetGuid()}",
                new { roleId = staff.GetProperty("roleId").GetGuid(), isEnabled = true });
            Assert.Equal(HttpStatusCode.NoContent, update.StatusCode);
            clock.Advance(TimeSpan.FromSeconds(15));

            var refresh = await SendAsync(browser, HttpMethod.Post, refreshUrl, new { sessionId = login.SessionId });
            if (!extendOnActivity)
            {
                Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
                Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetAsync("/api/auth/me")).StatusCode);
                refresh.Dispose();
                return;
            }

            Assert.Contains(refresh.Headers.GetValues("Set-Cookie"), cookie =>
                cookie.StartsWith("__Host-FleetOS-Refresh=", StringComparison.Ordinal) && !cookie.StartsWith(login.RefreshCookie + ";", StringComparison.Ordinal));
            var refreshed = await ReadJsonAsync(refresh);
            api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.GetProperty("accessToken").GetString());

            clock.Advance(TimeSpan.FromSeconds(26));
            Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetAsync("/api/auth/me")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(browser, HttpMethod.Post, refreshUrl, null)).StatusCode);

            login = await LoginAsync(browser, email, password);
            using var wrongSession = await SendAsync(browser, HttpMethod.Post, refreshUrl, new { sessionId = Guid.NewGuid() });
            Assert.Equal(HttpStatusCode.Unauthorized, wrongSession.StatusCode);
            refreshed = await ReadJsonAsync(await SendAsync(browser, HttpMethod.Post, refreshUrl, new { sessionId = login.SessionId }));
            api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", refreshed.GetProperty("accessToken").GetString());

            using var replayClient = testHost.CreateHttpsClient(handleCookies: false);
            using var replayCsrfResponse = await replayClient.GetAsync("/api/auth/csrf");
            var csrfCookie = Assert.Single(replayCsrfResponse.Headers.GetValues("Set-Cookie")).Split(';')[0];
            var csrf = await ReadJsonAsync(replayCsrfResponse);
            using var replay = new HttpRequestMessage(HttpMethod.Post, refreshUrl);
            replay.Headers.Add("Cookie", $"{csrfCookie}; {login.RefreshCookie}");
            replay.Headers.Add("X-CSRF-TOKEN", csrf.GetProperty("token").GetString());
            Assert.Equal(HttpStatusCode.Unauthorized, (await replayClient.SendAsync(replay)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetAsync("/api/auth/me")).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await SendAsync(browser, HttpMethod.Post, refreshUrl, null)).StatusCode);

            login = await LoginAsync(browser, email, password);
            api.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
            Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(browser, HttpMethod.Post, "/api/auth/logout", null)).StatusCode);
            Assert.Equal(HttpStatusCode.Unauthorized, (await api.GetAsync("/api/auth/me")).StatusCode);
        }
        finally
        {
            await testHost.DeleteTestDatabasesAsync();
        }
    }

    private sealed class TestClock : TimeProvider
    {
        private DateTimeOffset utcNow = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => utcNow;
        public void Advance(TimeSpan offset) => utcNow = utcNow.Add(offset);
    }
}
