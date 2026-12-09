SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.Users',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users (
        Id int IDENTITY PRIMARY KEY,
        Username nvarchar(80) NOT NULL,
        NormalizedUsername nvarchar(80) NOT NULL UNIQUE,
        DisplayName nvarchar(150) NOT NULL,
        PasswordHash nvarchar(512) NOT NULL,
        IsActive bit NOT NULL DEFAULT 1,
        FailedAttempts int NOT NULL DEFAULT 0 CHECK (FailedAttempts BETWEEN 0 AND 5),
        LockedUntilUtc datetime2 NULL,
        SecurityStamp uniqueidentifier NOT NULL DEFAULT NEWID(),
        LastLoginUtc datetime2 NULL,
        CreatedUtc datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
END;
IF OBJECT_ID(N'dbo.Roles',N'U') IS NULL
    CREATE TABLE dbo.Roles (Id int IDENTITY PRIMARY KEY, Name nvarchar(80) NOT NULL UNIQUE);
IF OBJECT_ID(N'dbo.UserRoles',N'U') IS NULL
    CREATE TABLE dbo.UserRoles (
        UserId int NOT NULL REFERENCES dbo.Users(Id),
        RoleId int NOT NULL REFERENCES dbo.Roles(Id),
        PRIMARY KEY(UserId,RoleId)
    );
IF NOT EXISTS (SELECT 1 FROM dbo.Roles WHERE Name=N'SuperAdmin')
    INSERT dbo.Roles(Name) VALUES(N'SuperAdmin');
COMMIT;
