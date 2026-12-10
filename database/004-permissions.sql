SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.Permissions',N'U') IS NULL
    CREATE TABLE dbo.Permissions (
        Id int IDENTITY PRIMARY KEY,
        Code varchar(100) NOT NULL UNIQUE,
        ModuleName nvarchar(80) NOT NULL,
        ActionName nvarchar(80) NOT NULL
    );
IF OBJECT_ID(N'dbo.RolePermissions',N'U') IS NULL
    CREATE TABLE dbo.RolePermissions (
        RoleId int NOT NULL REFERENCES dbo.Roles(Id),
        PermissionId int NOT NULL REFERENCES dbo.Permissions(Id),
        PRIMARY KEY(RoleId,PermissionId)
    );
GO
INSERT dbo.Permissions(Code,ModuleName,ActionName)
SELECT s.Code,s.ModuleName,s.ActionName
FROM (VALUES ('settings.view',N'Company Settings',N'View'),
             ('settings.edit',N'Company Settings',N'Edit'),
             ('users.view',N'User Management',N'View'),
             ('roles.view',N'Role Management',N'View')) s(Code,ModuleName,ActionName)
WHERE NOT EXISTS(SELECT 1 FROM dbo.Permissions p WHERE p.Code=s.Code);
COMMIT;
