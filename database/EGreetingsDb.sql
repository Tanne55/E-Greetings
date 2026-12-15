-- Script tạo CSDL E-Greetings (SQL Server 2019 trở lên). Chạy lại nhiều lần không lỗi.
-- Bản ghi mẫu (danh mục, mẫu thiệp, tài khoản Admin) do ứng dụng tự thêm ở lần chạy đầu.
IF DB_ID(N'EGreetingsDb') IS NULL CREATE DATABASE [EGreetingsDb];
GO
USE [EGreetingsDb];
GO
SET QUOTED_IDENTIFIER ON; -- bắt buộc để tạo chỉ mục có điều kiện lọc
GO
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
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [FullName] nvarchar(100) NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(20) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [Categories] (
        [CategoryId] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Slug] varchar(120) NOT NULL,
        [Description] nvarchar(500) NULL,
        [EventDay] tinyint NULL,
        [EventMonth] tinyint NULL,
        [DisplayOrder] int NOT NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK_Categories] PRIMARY KEY ([CategoryId]),
        CONSTRAINT [CK_Categories_EventDay] CHECK ([EventDay] BETWEEN 1 AND 31),
        CONSTRAINT [CK_Categories_EventMonth] CHECK ([EventMonth] BETWEEN 1 AND 12)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [Feedbacks] (
        [FeedbackId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NULL,
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [Content] nvarchar(2000) NOT NULL,
        [IsRead] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Feedbacks] PRIMARY KEY ([FeedbackId]),
        CONSTRAINT [FK_Feedbacks_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [Subscriptions] (
        [SubscriptionId] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [Mode] varchar(10) NOT NULL,
        [Message] nvarchar(500) NULL,
        [SendTime] time(0) NOT NULL DEFAULT ('08:00'),
        [Status] varchar(10) NOT NULL,
        [StartDate] date NULL,
        [EndDate] date NULL,
        [LastSentDate] date NULL,
        [NextTemplateIndex] int NOT NULL,
        [StatusNote] nvarchar(300) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Subscriptions] PRIMARY KEY ([SubscriptionId]),
        CONSTRAINT [CK_Subscriptions_Mode] CHECK ([Mode] IN ('Auto','Selected')),
        CONSTRAINT [CK_Subscriptions_Status] CHECK ([Status] IN ('Pending','Active','Inactive')),
        CONSTRAINT [FK_Subscriptions_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [Templates] (
        [TemplateId] int NOT NULL IDENTITY,
        [CategoryId] int NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [ImagePath] nvarchar(300) NOT NULL,
        [DefaultMessage] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedById] nvarchar(450) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Templates] PRIMARY KEY ([TemplateId]),
        CONSTRAINT [FK_Templates_AspNetUsers_CreatedById] FOREIGN KEY ([CreatedById]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Templates_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([CategoryId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [Payments] (
        [PaymentId] int NOT NULL IDENTITY,
        [SubscriptionId] int NOT NULL,
        [PeriodStart] date NOT NULL,
        [PeriodEnd] date NOT NULL,
        [Amount] decimal(12,2) NOT NULL,
        [Provider] varchar(10) NOT NULL,
        [TransferCode] varchar(100) NOT NULL,
        [StripeSessionId] varchar(100) NULL,
        [Status] varchar(10) NOT NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [ReviewedById] nvarchar(450) NULL,
        [ReviewedAt] datetime2 NULL,
        [RejectReason] nvarchar(300) NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([PaymentId]),
        CONSTRAINT [CK_Payments_Amount] CHECK ([Amount] > 0),
        CONSTRAINT [CK_Payments_Period] CHECK ([PeriodEnd] >= [PeriodStart]),
        CONSTRAINT [CK_Payments_Provider] CHECK ([Provider] IN ('Transfer','Stripe')),
        CONSTRAINT [CK_Payments_Status] CHECK ([Status] IN ('Pending','Approved','Rejected')),
        CONSTRAINT [FK_Payments_AspNetUsers_ReviewedById] FOREIGN KEY ([ReviewedById]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Payments_Subscriptions_SubscriptionId] FOREIGN KEY ([SubscriptionId]) REFERENCES [Subscriptions] ([SubscriptionId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [SubscriptionRecipients] (
        [RecipientId] int NOT NULL IDENTITY,
        [SubscriptionId] int NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        CONSTRAINT [PK_SubscriptionRecipients] PRIMARY KEY ([RecipientId]),
        CONSTRAINT [FK_SubscriptionRecipients_Subscriptions_SubscriptionId] FOREIGN KEY ([SubscriptionId]) REFERENCES [Subscriptions] ([SubscriptionId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [Cards] (
        [CardId] int NOT NULL IDENTITY,
        [TemplateId] int NOT NULL,
        [SenderId] nvarchar(450) NOT NULL,
        [SubscriptionId] int NULL,
        [Message] nvarchar(1000) NOT NULL,
        [PhotoPath] nvarchar(300) NULL,
        [YoutubeUrl] nvarchar(300) NULL,
        [CreatedAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_Cards] PRIMARY KEY ([CardId]),
        CONSTRAINT [FK_Cards_AspNetUsers_SenderId] FOREIGN KEY ([SenderId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Cards_Subscriptions_SubscriptionId] FOREIGN KEY ([SubscriptionId]) REFERENCES [Subscriptions] ([SubscriptionId]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Cards_Templates_TemplateId] FOREIGN KEY ([TemplateId]) REFERENCES [Templates] ([TemplateId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [SubscriptionTemplates] (
        [SubscriptionId] int NOT NULL,
        [TemplateId] int NOT NULL,
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_SubscriptionTemplates] PRIMARY KEY ([SubscriptionId], [TemplateId]),
        CONSTRAINT [FK_SubscriptionTemplates_Subscriptions_SubscriptionId] FOREIGN KEY ([SubscriptionId]) REFERENCES [Subscriptions] ([SubscriptionId]) ON DELETE CASCADE,
        CONSTRAINT [FK_SubscriptionTemplates_Templates_TemplateId] FOREIGN KEY ([TemplateId]) REFERENCES [Templates] ([TemplateId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE TABLE [CardTransactions] (
        [TransactionId] int NOT NULL IDENTITY,
        [CardId] int NOT NULL,
        [RecipientEmail] nvarchar(256) NOT NULL,
        [Subject] nvarchar(200) NOT NULL,
        [SentAt] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [Status] varchar(10) NOT NULL,
        [ErrorMessage] nvarchar(500) NULL,
        CONSTRAINT [PK_CardTransactions] PRIMARY KEY ([TransactionId]),
        CONSTRAINT [CK_CardTransactions_Status] CHECK ([Status] IN ('Sent','Failed')),
        CONSTRAINT [FK_CardTransactions_Cards_CardId] FOREIGN KEY ([CardId]) REFERENCES [Cards] ([CardId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_Cards_SenderId] ON [Cards] ([SenderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_Cards_SubscriptionId] ON [Cards] ([SubscriptionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_Cards_TemplateId] ON [Cards] ([TemplateId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_CardTransactions_CardId] ON [CardTransactions] ([CardId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_CardTransactions_SentAt] ON [CardTransactions] ([SentAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Categories_Name] ON [Categories] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Categories_Slug] ON [Categories] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_Feedbacks_UserId] ON [Feedbacks] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_Payments_ReviewedById] ON [Payments] ([ReviewedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Payments_StripeSessionId] ON [Payments] ([StripeSessionId]) WHERE [StripeSessionId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Payments_SubscriptionId_PeriodStart] ON [Payments] ([SubscriptionId], [PeriodStart]) WHERE [Status] <> ''Rejected''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SubscriptionRecipients_SubscriptionId_Email] ON [SubscriptionRecipients] ([SubscriptionId], [Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UX_Subscriptions_UserId_Open] ON [Subscriptions] ([UserId]) WHERE [Status] IN (''Pending'',''Active'')');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_SubscriptionTemplates_TemplateId] ON [SubscriptionTemplates] ([TemplateId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_Templates_CategoryId_IsActive] ON [Templates] ([CategoryId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    CREATE INDEX [IX_Templates_CreatedById] ON [Templates] ([CreatedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203123802_Initial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261203123802_Initial', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209163302_SepayPayment'
)
BEGIN
    ALTER TABLE [Payments] ADD [PayCode] varchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209163302_SepayPayment'
)
BEGIN
    ALTER TABLE [Payments] ADD [SepayId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209163302_SepayPayment'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Payments_PayCode] ON [Payments] ([PayCode]) WHERE [PayCode] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209163302_SepayPayment'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Payments_SepayId] ON [Payments] ([SepayId]) WHERE [SepayId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209163302_SepayPayment'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209163302_SepayPayment', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215073957_RemoveStripe'
)
BEGIN
    DROP INDEX [IX_Payments_StripeSessionId] ON [Payments];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215073957_RemoveStripe'
)
BEGIN
    ALTER TABLE [Payments] DROP CONSTRAINT [CK_Payments_Provider];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215073957_RemoveStripe'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Payments]') AND [c].[name] = N'Provider');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Payments] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Payments] DROP COLUMN [Provider];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215073957_RemoveStripe'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Payments]') AND [c].[name] = N'StripeSessionId');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Payments] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [Payments] DROP COLUMN [StripeSessionId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215073957_RemoveStripe'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261215073957_RemoveStripe', N'10.0.15');
END;

COMMIT;
GO

