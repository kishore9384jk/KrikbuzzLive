using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Krikbuzz.Live.Tests;
public class WicketPushTests
{
    [Fact]
    public async Task Authenticated_subscription_sends_encrypted_wicket_notification_to_mock_push_server()
    {
        await using var app = new PushFactory();
        using var fan = await app.ClientAsync();
        using var admin = await app.ClientAsync(true);
        using var other = await app.ClientAsync();
        using var encryptionKey = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        var q = encryptionKey.ExportParameters(false).Q;
        var key = new byte[65]; key[0] = 4; q.X!.CopyTo(key, 1); q.Y!.CopyTo(key, 33);
        static string Encode(byte[] value) => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var config = await fan.GetFromJsonAsync<JsonElement>("/api/push/config");
        Assert.True(config.GetProperty("enabled").GetBoolean());
        var sub = await fan.PostAsJsonAsync("/api/push/matches/demo", new
        {
            endpoint = "https://fcm.googleapis.com/fcm/send/synthetic-browser-token",
            keys = new { p256dh = Encode(key), auth = Encode(RandomNumberGenerator.GetBytes(16)) }
        });
        Assert.Equal(HttpStatusCode.Created, sub.StatusCode);
        var id = (await sub.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(HttpStatusCode.NotFound, (await other.DeleteAsync($"/api/push/subscriptions/{id}")).StatusCode);
        var teams = await admin.GetFromJsonAsync<JsonElement>("/api/teams");
        var match = await admin.GetFromJsonAsync<JsonElement>("/api/matches/demo");
        var m = match.GetProperty("match");
        var a = teams.EnumerateArray().Single(x => x.GetProperty("id").GetInt32() == m.GetProperty("teamAId").GetInt32());
        var b = teams.EnumerateArray().Single(x => x.GetProperty("id").GetInt32() == m.GetProperty("teamBId").GetInt32());
        var delivery = await admin.PostAsJsonAsync("/api/matches/demo/balls", new
        {
            runs = 0, extras = 0, extraType = "None", wicket = true, wicketType = "Bowled",
            batsmanId = a.GetProperty("players")[0].GetProperty("id").GetInt32(),
            bowlerId = b.GetProperty("players")[6].GetProperty("id").GetInt32()
        });
        delivery.EnsureSuccessStatusCode();
        var encrypted = await app.Received.Task.WaitAsync(TimeSpan.FromSeconds(20));
        Assert.True(encrypted);
        Assert.Equal(HttpStatusCode.NoContent, (await fan.DeleteAsync($"/api/push/subscriptions/{id}")).StatusCode);
    }
    private sealed class PushFactory : ApiFactory
    {
        public TaskCompletionSource<bool> Received { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            var keys = WebPush.VapidHelper.GenerateVapidKeys();
            builder.UseSetting("Push:Enabled", "true");
            builder.UseSetting("Push:Subject", "mailto:demo@example.test");
            builder.UseSetting("Push:PublicKey", keys.PublicKey);
            builder.UseSetting("Push:PrivateKey", keys.PrivateKey);
            builder.UseSetting("Push:PollSeconds", "2");
            builder.ConfigureTestServices(services => services.AddHttpClient("wicket-push")
                .ConfigurePrimaryHttpMessageHandler(() => new PushHandler(Received)));
        }
    }
    private sealed class PushHandler(TaskCompletionSource<bool> received) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var bytes = await request.Content!.ReadAsByteArrayAsync(ct);
            received.TrySetResult(request.RequestUri!.Host == "fcm.googleapis.com" && bytes.Length > 40 &&
                request.Content.Headers.ContentEncoding.Count > 0 && !System.Text.Encoding.UTF8.GetString(bytes).Contains("Wicket!"));
            return new HttpResponseMessage(HttpStatusCode.Created);
        }
    }
}
