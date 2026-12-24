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

