namespace RNotes.Infrastructure.Database
{
    public static class SqlInitScript
    {
        public static string InitScript => $@"
-- 1. Таблица пользователей
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Users' and xtype='U')
CREATE TABLE [dbo].[Users] (
    [Id]           INT            IDENTITY (1, 1) NOT NULL,
    [Username]     NVARCHAR (50)  NOT NULL UNIQUE,
    [PasswordHash] NVARCHAR (MAX) NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC)
);

-- Обновление: Добавляем колонку RememberToken, если её нет
IF NOT EXISTS(SELECT * FROM sys.columns WHERE Name = N'RememberToken' AND Object_ID = Object_ID(N'Users'))
BEGIN
    ALTER TABLE [dbo].[Users] ADD [RememberToken] NVARCHAR(255) NULL;
END

-- 2. Таблица категорий
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Categories' and xtype='U')
CREATE TABLE [dbo].[Categories] (
    [Id]       INT            IDENTITY (1, 1) NOT NULL,
    [Name]     NVARCHAR (100) NOT NULL,
    [Color]    NVARCHAR (7)   NULL,
    [ParentId] INT            NULL,
    [UserId]   INT            NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    FOREIGN KEY ([ParentId]) REFERENCES [dbo].[Categories] ([Id]),
    FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([Id])
);

IF NOT EXISTS (SELECT * FROM sys.columns WHERE Name = N'UserId' AND Object_ID = Object_ID(N'Categories'))
BEGIN
    ALTER TABLE [dbo].[Categories] ADD [UserId] INT NULL;
    ALTER TABLE [dbo].[Categories] ADD CONSTRAINT [FK_Categories_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([Id]);
END

-- 3. Таблица заметок
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Notes' and xtype='U')
CREATE TABLE [dbo].[Notes] (
    [Id]           INT            IDENTITY (1, 1) NOT NULL,
    [Title]        NVARCHAR (255) NOT NULL,
    [Content]      NVARCHAR (MAX) NULL,
    [CreatedDate]  DATETIME       NOT NULL,
    [ModifiedDate] DATETIME       NOT NULL,
    [CategoryId]   INT            NULL,
    [UserId]       INT            NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    CONSTRAINT [FK_Notes_Categories] FOREIGN KEY ([CategoryId]) REFERENCES [dbo].[Categories] ([Id]),
    CONSTRAINT [FK_Notes_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([Id])
);

IF NOT EXISTS (SELECT * FROM sys.columns WHERE Name = N'UserId' AND Object_ID = Object_ID(N'Notes'))
BEGIN
    ALTER TABLE [dbo].[Notes] ADD [UserId] INT NULL;
    ALTER TABLE [dbo].[Notes] ADD CONSTRAINT [FK_Notes_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([Id]);
END

-- 4. Теги и связи (без изменений, но для полноты скрипта)
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Tags' and xtype='U')
CREATE TABLE [dbo].[Tags] (
    [Id]   INT            IDENTITY (1, 1) NOT NULL,
    [Name] NVARCHAR (50)  NOT NULL,
    PRIMARY KEY CLUSTERED ([Id] ASC),
    UNIQUE NONCLUSTERED ([Name] ASC)
);

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='NoteTags' and xtype='U')
CREATE TABLE [dbo].[NoteTags] (
    [NoteId] INT NOT NULL,
    [TagId]  INT NOT NULL,
    PRIMARY KEY CLUSTERED ([NoteId] ASC, [TagId] ASC),
    FOREIGN KEY ([NoteId]) REFERENCES [dbo].[Notes] ([Id]) ON DELETE CASCADE,
    FOREIGN KEY ([TagId]) REFERENCES [dbo].[Tags] ([Id]) ON DELETE CASCADE
);
";
    }
}