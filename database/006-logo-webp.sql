SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.CompanySettings') AND name=N'CK_CompanySettings_Logo')
    ALTER TABLE dbo.CompanySettings DROP CONSTRAINT CK_CompanySettings_Logo;
ALTER TABLE dbo.CompanySettings WITH CHECK ADD CONSTRAINT CK_CompanySettings_Logo CHECK (
    (Logo IS NULL AND LogoType IS NULL) OR
    (Logo IS NOT NULL AND LogoType IS NOT NULL AND LogoType IN ('image/png','image/jpeg','image/webp')
    AND DATALENGTH(Logo) BETWEEN 1 AND 1048576));
COMMIT;
