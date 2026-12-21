namespace KrikbuzzLive.API.Configuration;

public static class CorsConfiguration
{
    public const string PolicyName = "AngularClientPolicy";

    public static IServiceCollection AddAngularCors(this IServiceCollection services, IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                      ?? new[] { "http://localhost:4200" };

        services.AddCors(options =>
        {
            options.AddPolicy(PolicyName, policy => policy
                .WithOrigins(origins)
                .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE", "OPTIONS")
                .WithHeaders("Content-Type", "Authorization", "Accept"));
        });

        return services;
    }
}
