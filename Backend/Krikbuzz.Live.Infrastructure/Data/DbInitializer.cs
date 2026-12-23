using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Krikbuzz.Live.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config, CancellationToken ct = default)
    {
        await using var scope = services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<AppDbContext>();
        if (config.GetValue("Database:AutoInitialize", true))
        {
            // With SQL Server migrations present, apply them; otherwise create the schema directly.
            if (db.Database.IsSqlServer() && db.Database.GetMigrations().Any()) await db.Database.MigrateAsync(ct);
            else await db.Database.EnsureCreatedAsync(ct);
        }
        await services.GetRequiredService<KeyRotationService>().EnsureKeyAsync(ct);
        await sp.GetRequiredService<IDistributedLock>().ExecuteAsync("seed", async () =>
        {
            if (!await db.Matches.AnyAsync(m => m.Id == Match.DemoId, ct))
            {
                var a = Side("Coastal Comets", "COM", ["Arun Vale", "Bala Reef", "Chet Marlow", "Dev Anchor", "Eli Brook", "Farid Cove", "Gopi Sand", "Hari Tide", "Ivan Shoal", "Jai Harbor", "Kiran Surf"]);
                var b = Side("Summit Falcons", "FAL", ["Liam Crest", "Mani Ridge", "Nikhil Peak", "Omar Slate", "Pavan Cliff", "Quinn Frost", "Ravi Stone", "Sam Glacier", "Tarun Pine", "Uday Flint", "Vik Summit"]);
                db.Teams.AddRange(a, b);
                await db.SaveChangesAsync(ct);
                db.Matches.Add(new Match { Id = Match.DemoId, Name = "Comets v Falcons (Demo)", Status = MatchStatus.Live, TeamAId = a.Id, TeamBId = b.Id, StartTime = DateTime.UtcNow });
                db.Innings.Add(new Innings { MatchId = Match.DemoId, InningsNumber = 1, BattingTeamId = a.Id, BowlingTeamId = b.Id });
            }
            var email = config["Admin:Email"]?.Trim().ToLowerInvariant();
            var password = config["Admin:Password"];
            if (!string.IsNullOrEmpty(email) && !string.IsNullOrEmpty(password) && !await db.Users.AnyAsync(u => u.Email == email, ct))
            {
                if (!new StrongPasswordAttribute().IsValid(password))
                    throw new InvalidOperationException("Admin:Password does not meet the password rules.");
                var admin = new User { Name = "Administrator", Email = email, Role = Roles.Admin };
                admin.PasswordHash = sp.GetRequiredService<IPasswordService>().Hash(admin, password);
                db.Users.Add(admin);
            }
            await db.SaveChangesAsync(ct);
            return true;
        }, ct);
    }

    private static Team Side(string name, string code, string[] players) => new()
    {
        Name = name, ShortName = code, Country = "Fictional",
        Players = players.Select((p, i) => new Player { Name = p, BattingOrder = i + 1, Role = i < 6 ? "Batter" : "Bowler" }).ToList()
    };
}
