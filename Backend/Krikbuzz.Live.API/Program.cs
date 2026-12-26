using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using StackExchange.Redis;

// Generate once locally. Store the private key only in user-secrets or a deployment secret store.
if (args.Contains("--generate-vapid-keys", StringComparer.Ordinal))
{
    var keys = WebPush.VapidHelper.GenerateVapidKeys();
    Console.WriteLine($"Push:PublicKey = {keys.PublicKey}");
    Console.WriteLine($"Push:PrivateKey = {keys.PrivateKey}");
    return;
}

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var services = builder.Services;

builder.Host.UseSerilog((ctx, log) => log.ReadFrom.Configuration(ctx.Configuration).Enrich.FromLogContext().WriteTo.Console());

services.AddOptions<JwtOptions>().Bind(config.GetSection("Jwt"))
    .Validate(o => !string.IsNullOrWhiteSpace(o.Issuer) && !string.IsNullOrWhiteSpace(o.Audience)
        && o.AccessTokenMinutes is >= 1 and <= 60 && o.RefreshTokenDays is >= 1 and <= 90 && o.KeyRotationDays >= 1,
        "Configure valid JWT issuer, audience and lifetimes.").ValidateOnStart();
services.Configure<KeyStorageOptions>(config.GetSection("KeyStorage"));
services.Configure<GeminiOptions>(config.GetSection("Gemini"));
services.Configure<GroqOptions>(config.GetSection("Groq"));
services.Configure<AiOptions>(config.GetSection("AI"));
services.Configure<PushOptions>(config.GetSection("Push"));
services.AddSingleton<AiQuotaGate>();
services.AddSingleton(sp => sp.GetRequiredService<IOptions<PushOptions>>().Value);
services.AddScoped<IWicketSubscriptionRepository, WicketSubscriptionRepository>();
services.AddScoped<IAdminMetricsRepository, AdminMetricsRepository>();
services.AddScoped<WicketSubscriptionService>();
services.AddHttpClient("wicket-push", c => c.Timeout = TimeSpan.FromSeconds(15))
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
services.AddHostedService<WicketPushBackgroundService>();
services.Configure<SimulatorOptions>(config.GetSection("Simulator"));

// SQL Server Express is the default. SQLite is an explicit development/test option only.
var sqlite = string.Equals(config["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);
if (sqlite && !builder.Environment.IsDevelopment())
    throw new InvalidOperationException("SQLite mode is for Development only.");
services.AddDbContext<AppDbContext>(o =>
{
    if (sqlite) o.UseSqlite(config.GetConnectionString("Default"));
    else o.UseSqlServer(config.GetConnectionString("Default"));
});

var keyStorage = config.GetSection("KeyStorage").Get<KeyStorageOptions>() ?? new();
var keyDirectory = Path.GetFullPath(keyStorage.Path);
Directory.CreateDirectory(keyDirectory);
if (!OperatingSystem.IsWindows())
    File.SetUnixFileMode(keyDirectory, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
var protection = services.AddDataProtection().SetApplicationName("Krikbuzz.Live")
    .PersistKeysToFileSystem(new DirectoryInfo(Path.GetFullPath(Path.Combine(keyStorage.Path, "protection"))));
if (!string.IsNullOrEmpty(keyStorage.CertificatePath))
    protection.ProtectKeysWithCertificate(X509CertificateLoader.LoadPkcs12FromFile(keyStorage.CertificatePath, keyStorage.CertificatePassword));
else if (OperatingSystem.IsWindows())
    protection.ProtectKeysWithDpapi(); // Windows SQL Express development: protect the key ring per Windows user.
else if (!builder.Environment.IsDevelopment())
    throw new InvalidOperationException("Production on Linux requires KeyStorage:CertificatePath for at-rest key protection.");

services.AddSingleton(TimeProvider.System);
services.AddSingleton<RSAKeyManager>();
services.AddSingleton<KeyRing>();
services.AddSingleton<MatchSignal>();
services.AddSingleton<BallFeed>();
services.AddSingleton<RedisRelay>();
services.AddSingleton<ICommitNotifier>(sp => sp.GetRequiredService<RedisRelay>());
services.AddHostedService(sp => sp.GetRequiredService<RedisRelay>());
services.AddSingleton<RealtimeService>();
services.AddSingleton<IRealtimeService>(sp => sp.GetRequiredService<RealtimeService>());

services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
services.AddSingleton<IPasswordService, PasswordService>();
services.AddSingleton(sp => sp.GetRequiredService<IOptions<JwtOptions>>().Value);

services.AddScoped<IDistributedLock, DistributedLock>();
services.AddScoped<IUserRepository, UserRepository>();
services.AddScoped<IMatchRepository, MatchRepository>();
services.AddScoped<IPredictionRepository, PredictionRepository>();
services.AddScoped<IChatRepository, ChatRepository>();
services.AddScoped<IChatRateLimiter, DatabaseChatRateLimiter>();
services.AddScoped<IInsightRepository, InsightRepository>();
services.AddScoped<ISigningKeyRepository, SigningKeyRepository>();
services.AddScoped<IJwtTokenService, JwtTokenService>();
services.AddScoped<IAuthService, AuthService>();
services.AddScoped<IMatchService, MatchService>();
services.AddScoped<IBallService, BallService>();
services.AddScoped<IPredictionService, PredictionService>();
services.AddScoped<IChatModerationService, ChatModerationService>();
services.AddScoped<IChatService, ChatService>();
services.AddScoped<ICommentaryService, CommentaryService>();
services.AddScoped<SummaryCommentaryService>();
services.AddScoped<InningsInsightService>();
services.AddScoped<IAskMatchService, AskMatchService>();
services.AddHttpClient<IAIService, ProviderAIService>(http => http.Timeout = Timeout.InfiniteTimeSpan);

services.AddSingleton<KeyRotationService>();
services.AddHostedService(sp => sp.GetRequiredService<KeyRotationService>());
services.AddHostedService<CommentaryBackgroundService>();
services.AddHostedService<BallSimulatorBackgroundService>();

services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<KeyRing, IOptions<JwtOptions>>((o, ring, jwt) =>
    {
        o.MapInboundClaims = false;
        o.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true, ValidIssuer = jwt.Value.Issuer,
            ValidateAudience = true, ValidAudience = jwt.Value.Audience,
            ValidateLifetime = true, RequireExpirationTime = true, ClockSkew = TimeSpan.FromSeconds(30),
            ValidateIssuerSigningKey = true, RequireSignedTokens = true,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            // Same key set that backs JWKS. Token headers such as jku are never followed.
            IssuerSigningKeyResolver = (_, _, kid, _) => ring.Resolve(kid),
            NameClaimType = "name", RoleClaimType = "role"
        };
        o.Events = new JwtBearerEvents
        {
            OnMessageReceived = ctx =>
            {
                // Browsers cannot set headers on WebSockets.
                if (ctx.Request.Path.StartsWithSegments("/hubs"))
                {
                    var token = ctx.Request.Query["access_token"].ToString();
                    if (token.Length > 0) ctx.Token = token;
                }
                return Task.CompletedTask;
            }
        };
    });
services.AddAuthorization();

services.AddCors(o => o.AddPolicy("angular", p => p
    .WithOrigins(config.GetSection("Cors:Origins").Get<string[]>() ?? [])
    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
    .WithHeaders("Authorization", "Content-Type", "X-Requested-With", "X-SignalR-User-Agent")));

services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = 429;
    foreach (var (policy, key) in new[] { ("auth", "RateLimits:AuthPerMinute"), ("ask", "RateLimits:AskPerMinute") })
        o.AddPolicy(policy, ctx => RateLimitPartition.GetFixedWindowLimiter(
            ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = config.GetValue(key, 20), Window = TimeSpan.FromMinutes(1) }));
});

services.AddControllers().AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var hubBuilder = services.AddSignalR().AddJsonProtocol(o => o.PayloadSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var redis = config["Redis:ConnectionString"];
if (!string.IsNullOrWhiteSpace(redis))
{
    var redisOptions = ConfigurationOptions.Parse(redis);
    redisOptions.AbortOnConnectFail = false;
    services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisOptions));
    hubBuilder.AddStackExchangeRedis(redis, options => {
        options.Configuration.ChannelPrefix = RedisChannel.Literal("krikbuzz:signalr:v1");
        options.Configuration.AbortOnConnectFail = false;
    });
}
services.AddEndpointsApiExplorer();
services.AddSwaggerGen(o =>
{
    o.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme { Type = SecuritySchemeType.Http, Scheme = "bearer", BearerFormat = "JWT" });
    o.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        [new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } }] = []
    });
});

var app = builder.Build();

app.UseSerilogRequestLogging();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<ExceptionHandlingMiddleware>();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
else { app.UseHsts(); app.UseHttpsRedirection(); }
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseRouting();
app.UseCors("angular");
app.UseWebSockets(new WebSocketOptions { KeepAliveInterval = TimeSpan.FromSeconds(30) });
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.MapHub<MatchHub>("/hubs/match");
app.MapHub<ChatHub>("/hubs/chat", o => { o.CloseOnAuthenticationExpiration = true; });
app.Map("/ws", RawWebSocketEndpoint.HandleAsync);

app.MapFallback(async context =>
{
    var path = context.Request.Path;

    if (path.StartsWithSegments("/api") ||
        path.StartsWithSegments("/hubs") ||
        path.StartsWithSegments("/ws") ||
        path.StartsWithSegments("/.well-known") ||
        (!HttpMethods.IsGet(context.Request.Method) &&
         !HttpMethods.IsHead(context.Request.Method)))
    {
        context.Response.StatusCode = 404;
        return;
    }

    var indexFile = Path.Combine(
        app.Environment.ContentRootPath,
        "wwwroot",
        "index.html");

    if (!File.Exists(indexFile))
    {
        context.Response.StatusCode = 404;
        return;
    }

    context.Response.ContentType = "text/html; charset=utf-8";
    context.Response.Headers["Cache-Control"] = "no-cache";

    await context.Response.SendFileAsync(indexFile);
});

await DbInitializer.InitializeAsync(app.Services, app.Configuration);
await app.RunAsync();

public partial class Program;
