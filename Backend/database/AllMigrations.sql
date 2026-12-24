IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [SigningKeys] (
        [Id] int NOT NULL IDENTITY,
        [KeyId] nvarchar(64) NOT NULL,
        [PublicKey] nvarchar(max) NOT NULL,
        [ProtectedPrivateKeyReference] nvarchar(200) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ExpiresAt] datetime2 NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_SigningKeys] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [Teams] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(80) NOT NULL,
        [ShortName] nvarchar(6) NOT NULL,
        [Country] nvarchar(60) NOT NULL,
        CONSTRAINT [PK_Teams] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(80) NOT NULL,
        [Email] nvarchar(254) NOT NULL,
        [PasswordHash] nvarchar(max) NOT NULL,
        [Role] nvarchar(10) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [Matches] (
        [Id] nvarchar(40) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Status] nvarchar(12) NOT NULL,
        [CurrentInnings] int NOT NULL,
        [TeamAId] int NOT NULL,
        [TeamBId] int NOT NULL,
        [OversPerInnings] int NOT NULL,
        [StartTime] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Matches] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Matches_Teams_TeamAId] FOREIGN KEY ([TeamAId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Matches_Teams_TeamBId] FOREIGN KEY ([TeamBId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [Players] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(80) NOT NULL,
        [TeamId] int NOT NULL,
        [Role] nvarchar(30) NOT NULL,
        [BattingOrder] int NOT NULL,
        CONSTRAINT [PK_Players] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Players_Teams_TeamId] FOREIGN KEY ([TeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [ChatRateAttempts] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ChatRateAttempts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChatRateAttempts_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [TokenHash] nvarchar(64) NOT NULL,
        [ExpiresAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [RevokedAt] datetime2 NULL,
        [ReplacedByTokenHash] nvarchar(64) NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [ChatMessages] (
        [Id] bigint NOT NULL IDENTITY,
        [MatchId] nvarchar(40) NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Text] nvarchar(300) NOT NULL,
        [IsModerated] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ChatMessages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChatMessages_Matches_MatchId] FOREIGN KEY ([MatchId]) REFERENCES [Matches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ChatMessages_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [Innings] (
        [Id] int NOT NULL IDENTITY,
        [MatchId] nvarchar(40) NOT NULL,
        [InningsNumber] int NOT NULL,
        [BattingTeamId] int NOT NULL,
        [BowlingTeamId] int NOT NULL,
        CONSTRAINT [PK_Innings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Innings_Matches_MatchId] FOREIGN KEY ([MatchId]) REFERENCES [Matches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Innings_Teams_BattingTeamId] FOREIGN KEY ([BattingTeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Innings_Teams_BowlingTeamId] FOREIGN KEY ([BowlingTeamId]) REFERENCES [Teams] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [Predictions] (
        [Id] bigint NOT NULL IDENTITY,
        [MatchId] nvarchar(40) NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Innings] int NOT NULL,
        [Over] int NOT NULL,
        [Bucket] nvarchar(5) NOT NULL,
        [Points] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [IsScored] bit NOT NULL,
        [IsVoid] bit NOT NULL,
        CONSTRAINT [PK_Predictions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Predictions_Matches_MatchId] FOREIGN KEY ([MatchId]) REFERENCES [Matches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Predictions_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [Balls] (
        [Id] bigint NOT NULL IDENTITY,
        [MatchId] nvarchar(40) NOT NULL,
        [InningsId] int NOT NULL,
        [Seq] int NOT NULL,
        [OverNumber] int NOT NULL,
        [BallNumber] int NOT NULL,
        [Runs] int NOT NULL,
        [Extras] int NOT NULL,
        [ExtraType] nvarchar(10) NOT NULL,
        [IsLegalDelivery] bit NOT NULL,
        [Wicket] bit NOT NULL,
        [WicketType] nvarchar(20) NULL,
        [BatsmanId] int NOT NULL,
        [BowlerId] int NOT NULL,
        [DismissedPlayerId] int NULL,
        [Commentary] nvarchar(300) NULL,
        [AiCommentaryGenerated] bit NOT NULL,
        [CommentaryNextAttemptAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Balls] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Balls_Innings_InningsId] FOREIGN KEY ([InningsId]) REFERENCES [Innings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Balls_Matches_MatchId] FOREIGN KEY ([MatchId]) REFERENCES [Matches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Balls_Players_BatsmanId] FOREIGN KEY ([BatsmanId]) REFERENCES [Players] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Balls_Players_BowlerId] FOREIGN KEY ([BowlerId]) REFERENCES [Players] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Balls_Players_DismissedPlayerId] FOREIGN KEY ([DismissedPlayerId]) REFERENCES [Players] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE TABLE [InningsInsights] (
        [Id] int NOT NULL IDENTITY,
        [InningsId] int NOT NULL,
        [MatchId] nvarchar(40) NOT NULL,
        [InningsNumber] int NOT NULL,
        [Highlight1] nvarchar(300) NOT NULL,
        [Highlight2] nvarchar(300) NOT NULL,
        [Highlight3] nvarchar(300) NOT NULL,
        [AiGenerated] bit NOT NULL,
        [NextAttemptAt] datetime2 NOT NULL,
        CONSTRAINT [PK_InningsInsights] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InningsInsights_Innings_InningsId] FOREIGN KEY ([InningsId]) REFERENCES [Innings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InningsInsights_Matches_MatchId] FOREIGN KEY ([MatchId]) REFERENCES [Matches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Balls_AiCommentaryGenerated_CommentaryNextAttemptAt] ON [Balls] ([AiCommentaryGenerated], [CommentaryNextAttemptAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Balls_BatsmanId] ON [Balls] ([BatsmanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Balls_BowlerId] ON [Balls] ([BowlerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Balls_CreatedAt] ON [Balls] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Balls_DismissedPlayerId] ON [Balls] ([DismissedPlayerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Balls_InningsId_Seq] ON [Balls] ([InningsId], [Seq]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Balls_MatchId_Seq] ON [Balls] ([MatchId], [Seq]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ChatMessages_MatchId_CreatedAt] ON [ChatMessages] ([MatchId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ChatMessages_UserId] ON [ChatMessages] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ChatRateAttempts_UserId_CreatedAt] ON [ChatRateAttempts] ([UserId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Innings_BattingTeamId] ON [Innings] ([BattingTeamId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Innings_BowlingTeamId] ON [Innings] ([BowlingTeamId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Innings_MatchId_InningsNumber] ON [Innings] ([MatchId], [InningsNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_InningsInsights_AiGenerated_NextAttemptAt] ON [InningsInsights] ([AiGenerated], [NextAttemptAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_InningsInsights_InningsId] ON [InningsInsights] ([InningsId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InningsInsights_MatchId_InningsNumber] ON [InningsInsights] ([MatchId], [InningsNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Matches_CreatedAt] ON [Matches] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Matches_TeamAId] ON [Matches] ([TeamAId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Matches_TeamBId] ON [Matches] ([TeamBId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Players_TeamId_BattingOrder] ON [Players] ([TeamId], [BattingOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Predictions_MatchId_Innings_Over] ON [Predictions] ([MatchId], [Innings], [Over]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Predictions_UserId_MatchId_Innings_Over] ON [Predictions] ([UserId], [MatchId], [Innings], [Over]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId_CreatedAt] ON [RefreshTokens] ([UserId], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SigningKeys_IsActive] ON [SigningKeys] ([IsActive]) WHERE [IsActive] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SigningKeys_KeyId] ON [SigningKeys] ([KeyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222135647_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261222135647_InitialCreate', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222155237_AdminMatchControlsAndWicketPush'
)
BEGIN
    ALTER TABLE [Matches] ADD [AutoSimulate] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222155237_AdminMatchControlsAndWicketPush'
)
BEGIN
    CREATE TABLE [WicketSubscriptions] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [MatchId] nvarchar(40) NOT NULL,
        [EndpointHash] nvarchar(64) NOT NULL,
        [Endpoint] nvarchar(2048) NOT NULL,
        [P256dh] nvarchar(200) NOT NULL,
        [Auth] nvarchar(100) NOT NULL,
        [LastSeq] int NOT NULL,
        [NextAttemptAt] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_WicketSubscriptions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WicketSubscriptions_Matches_MatchId] FOREIGN KEY ([MatchId]) REFERENCES [Matches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_WicketSubscriptions_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222155237_AdminMatchControlsAndWicketPush'
)
BEGIN
    CREATE INDEX [IX_WicketSubscriptions_MatchId] ON [WicketSubscriptions] ([MatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222155237_AdminMatchControlsAndWicketPush'
)
BEGIN
    CREATE INDEX [IX_WicketSubscriptions_NextAttemptAt] ON [WicketSubscriptions] ([NextAttemptAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222155237_AdminMatchControlsAndWicketPush'
)
BEGIN
    CREATE UNIQUE INDEX [IX_WicketSubscriptions_UserId_MatchId_EndpointHash] ON [WicketSubscriptions] ([UserId], [MatchId], [EndpointHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261222155237_AdminMatchControlsAndWicketPush'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261222155237_AdminMatchControlsAndWicketPush', N'10.0.16');
END;

COMMIT;
GO

