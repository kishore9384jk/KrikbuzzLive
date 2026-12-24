using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Krikbuzz.Live.Infrastructure.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.Property(x => x.Name).HasMaxLength(80).IsRequired();
        b.Property(x => x.Email).HasMaxLength(254).IsRequired();
        b.Property(x => x.Role).HasMaxLength(10).IsRequired();
        b.HasIndex(x => x.Email).IsUnique();
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.Property(x => x.TokenHash).HasMaxLength(64).IsRequired();
        b.Property(x => x.ReplacedByTokenHash).HasMaxLength(64);
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => new { x.UserId, x.CreatedAt });
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    }
}

public class SigningKeyConfiguration : IEntityTypeConfiguration<SigningKey>
{
    public void Configure(EntityTypeBuilder<SigningKey> b)
    {
        b.Property(x => x.KeyId).HasMaxLength(64);
        b.Property(x => x.ProtectedPrivateKeyReference).HasMaxLength(200);
        b.HasIndex(x => x.KeyId).IsUnique();
        b.HasIndex(x => x.IsActive).IsUnique().HasFilter("[IsActive] = 1");
    }
}

public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> b)
    {
        b.Property(x => x.Name).HasMaxLength(80);
        b.Property(x => x.ShortName).HasMaxLength(6);
        b.Property(x => x.Country).HasMaxLength(60);
        b.HasMany(x => x.Players).WithOne().HasForeignKey(p => p.TeamId);
    }
}

public class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> b)
    {
        b.Property(x => x.Name).HasMaxLength(80);
        b.Property(x => x.Role).HasMaxLength(30);
        b.HasIndex(x => new { x.TeamId, x.BattingOrder }).IsUnique();
    }
}

public class MatchConfiguration : IEntityTypeConfiguration<Match>
{
    public void Configure(EntityTypeBuilder<Match> b)
    {
        b.Property(x => x.Id).HasMaxLength(40);
        b.Property(x => x.Name).HasMaxLength(120);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(12);
        b.HasIndex(x => x.CreatedAt);
        b.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamAId);
        b.HasOne<Team>().WithMany().HasForeignKey(x => x.TeamBId);
    }
}

public class InningsConfiguration : IEntityTypeConfiguration<Innings>
{
    public void Configure(EntityTypeBuilder<Innings> b)
    {
        b.HasIndex(x => new { x.MatchId, x.InningsNumber }).IsUnique();
        b.HasOne<Match>().WithMany().HasForeignKey(x => x.MatchId);
        b.HasOne<Team>().WithMany().HasForeignKey(x => x.BattingTeamId);
        b.HasOne<Team>().WithMany().HasForeignKey(x => x.BowlingTeamId);
    }
}

public class BallConfiguration : IEntityTypeConfiguration<Ball>
{
    public void Configure(EntityTypeBuilder<Ball> b)
    {
        b.Property(x => x.ExtraType).HasConversion<string>().HasMaxLength(10);
        b.Property(x => x.WicketType).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Commentary).HasMaxLength(300);
        b.HasIndex(x => new { x.MatchId, x.Seq }).IsUnique();
        b.HasIndex(x => new { x.InningsId, x.Seq });
        b.HasIndex(x => x.CreatedAt);
        b.HasIndex(x => new { x.AiCommentaryGenerated, x.CommentaryNextAttemptAt });
        b.HasOne<Match>().WithMany().HasForeignKey(x => x.MatchId);
        b.HasOne<Innings>().WithMany().HasForeignKey(x => x.InningsId);
        b.HasOne<Player>().WithMany().HasForeignKey(x => x.BatsmanId);
        b.HasOne<Player>().WithMany().HasForeignKey(x => x.BowlerId);
        b.HasOne<Player>().WithMany().HasForeignKey(x => x.DismissedPlayerId);
    }
}

public class PredictionConfiguration : IEntityTypeConfiguration<Prediction>
{
    public void Configure(EntityTypeBuilder<Prediction> b)
    {
        b.Property(x => x.Bucket).HasMaxLength(5);
        b.HasIndex(x => new { x.UserId, x.MatchId, x.Innings, x.Over }).IsUnique();
        b.HasIndex(x => new { x.MatchId, x.Innings, x.Over });
        b.HasOne<Match>().WithMany().HasForeignKey(x => x.MatchId);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    }
}

public class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> b)
    {
        b.Property(x => x.Text).HasMaxLength(300);
        b.HasIndex(x => new { x.MatchId, x.CreatedAt });
        b.HasIndex(x => x.UserId);
        b.HasOne<Match>().WithMany().HasForeignKey(x => x.MatchId);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    }
}


public class ChatRateAttemptConfiguration : IEntityTypeConfiguration<ChatRateAttempt>
{
    public void Configure(EntityTypeBuilder<ChatRateAttempt> b)
    {
        b.HasIndex(x => new { x.UserId, x.CreatedAt });
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    }
}

public class InningsInsightConfiguration : IEntityTypeConfiguration<InningsInsight>
{
    public void Configure(EntityTypeBuilder<InningsInsight> b)
    {
        b.Property(x => x.MatchId).HasMaxLength(40);
        b.Property(x => x.Highlight1).HasMaxLength(300);
        b.Property(x => x.Highlight2).HasMaxLength(300);
        b.Property(x => x.Highlight3).HasMaxLength(300);
        b.HasIndex(x => new { x.MatchId, x.InningsNumber }).IsUnique();
        b.HasIndex(x => new { x.AiGenerated, x.NextAttemptAt });
        b.HasOne<Innings>().WithMany().HasForeignKey(x => x.InningsId);
        b.HasOne<Match>().WithMany().HasForeignKey(x => x.MatchId);
    }
}

public class WicketSubscriptionConfiguration : IEntityTypeConfiguration<WicketSubscription>
{
    public void Configure(EntityTypeBuilder<WicketSubscription> b)
    {
        b.Property(x => x.MatchId).HasMaxLength(40);
        b.Property(x => x.EndpointHash).HasMaxLength(64);
        b.Property(x => x.Endpoint).HasMaxLength(2048);
        b.Property(x => x.P256dh).HasMaxLength(200);
        b.Property(x => x.Auth).HasMaxLength(100);
        b.HasIndex(x => new { x.UserId, x.MatchId, x.EndpointHash }).IsUnique();
        b.HasIndex(x => x.NextAttemptAt);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
        b.HasOne<Match>().WithMany().HasForeignKey(x => x.MatchId);
    }
}
