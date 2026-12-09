SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.CompanySettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.CompanySettings (
        Id int NOT NULL PRIMARY KEY CHECK (Id = 1),
        CompanyName nvarchar(150) NOT NULL CHECK (LEN(LTRIM(RTRIM(CompanyName))) > 0),
        Address nvarchar(500) NULL,
        GstNumber varchar(15) NULL,
        ContactNumber nvarchar(25) NULL,
        Email nvarchar(254) NULL,
        Logo varbinary(max) NULL,
        LogoType varchar(20) NULL,
        CONSTRAINT CK_CompanySettings_Logo CHECK ((Logo IS NULL AND LogoType IS NULL) OR
            (Logo IS NOT NULL AND LogoType IS NOT NULL AND LogoType IN ('image/png','image/jpeg') AND DATALENGTH(Logo) BETWEEN 1 AND 1048576))
    );
END;
IF OBJECT_ID(N'dbo.AppSettings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AppSettings (
        Id int NOT NULL PRIMARY KEY CHECK (Id = 1),
        DefaultLanguage varchar(2) NOT NULL CHECK (DefaultLanguage IN ('en','hi')),
        Currency char(3) NOT NULL CHECK (Currency = 'INR'),
        DateFormat varchar(10) NOT NULL CHECK (DateFormat IN ('dd-MM-yyyy','dd/MM/yyyy','yyyy-MM-dd')),
        FinancialYearStartMonth tinyint NOT NULL CHECK (FinancialYearStartMonth BETWEEN 1 AND 12)
    );
END;
IF NOT EXISTS (SELECT 1 FROM dbo.CompanySettings WHERE Id=1)
    INSERT dbo.CompanySettings (Id, CompanyName) VALUES (1, N'VK Masale');
IF NOT EXISTS (SELECT 1 FROM dbo.AppSettings WHERE Id=1)
    INSERT dbo.AppSettings VALUES (1, 'en', 'INR', 'dd-MM-yyyy', 4);
COMMIT;
