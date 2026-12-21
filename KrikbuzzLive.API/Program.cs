using KrikbuzzLive.API.Configuration;
using KrikbuzzLive.API.DAL;
using KrikbuzzLive.API.Middleware;
using KrikbuzzLive.API.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using KrikbuzzLive.API.Helpers;
using KrikbuzzLive.API.Services.Interfaces;
using KrikbuzzLive.API.Services.Implementations;
using KrikbuzzLive.API.Security.KeyManagement;
using KrikbuzzLive.API.Services.Interfaces;
using KrikbuzzLive.API.Services.Implementations;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using KrikbuzzLive.API.Configuration;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSqlServerDatabase(builder.Configuration);
builder.Services.AddAngularCors(builder.Configuration);
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddScoped<IAuthService, AuthService>();
var jwtSettings = builder.Configuration
    .GetSection("Jwt")
    .Get<JwtSettings>()
    ?? throw new InvalidOperationException("JWT configuration missing.");

builder.Services.Configure<JwtSettings>(
    builder.Configuration.GetSection("Jwt"));

var rsaKeyProvider = new RsaKeyProvider(builder.Configuration);

builder.Services.AddSingleton(rsaKeyProvider);

builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,

            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,

            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            IssuerSigningKey = rsaKeyProvider.SigningKey,

            ValidAlgorithms = new[]
            {
                SecurityAlgorithms.RsaSha256
            },

            NameClaimType = "name",
            RoleClaimType = "role",

            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

// Repository and service registrations are added here as features arrive in later phases.

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseCors(CorsConfiguration.PolicyName);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
await RoleSeeder.SeedRolesAsync(app.Services);

app.Run();
