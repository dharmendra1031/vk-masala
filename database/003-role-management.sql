SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF COL_LENGTH('dbo.Roles','IsInternal') IS NULL
    ALTER TABLE dbo.Roles ADD IsInternal bit NOT NULL CONSTRAINT DF_Roles_Internal DEFAULT 1;
IF COL_LENGTH('dbo.Roles','IsSystem') IS NULL
    ALTER TABLE dbo.Roles ADD IsSystem bit NOT NULL CONSTRAINT DF_Roles_System DEFAULT 0;
GO
DECLARE @roles TABLE (Name nvarchar(80), IsInternal bit);
INSERT @roles VALUES (N'SuperAdmin',1),(N'Admin',1),(N'Product Manager',1),
 (N'Order Manager',1),(N'Warehouse Manager',1),(N'Delivery Manager',1),
 (N'Finance Manager',1),(N'Support Executive',1),(N'Dealer',0),(N'Customer',0),(N'Marketing Partner',0);
INSERT dbo.Roles(Name,IsInternal,IsSystem)
 SELECT s.Name,s.IsInternal,1 FROM @roles s WHERE NOT EXISTS(SELECT 1 FROM dbo.Roles r WHERE r.Name=s.Name);
UPDATE r SET IsInternal=s.IsInternal,IsSystem=1 FROM dbo.Roles r JOIN @roles s ON s.Name=r.Name;
COMMIT;
