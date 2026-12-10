SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.AuditLogs',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuditLogs (
        Id bigint IDENTITY PRIMARY KEY,
        OccurredUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        ActorUserId int NULL REFERENCES dbo.Users(Id),
        ModuleName nvarchar(80) NOT NULL,
        ActionName nvarchar(80) NOT NULL,
        TargetId int NULL,
        Outcome varchar(12) NOT NULL CHECK(Outcome IN ('Success','Denied'))
    );
    CREATE INDEX IX_AuditLogs_Module_Id ON dbo.AuditLogs(ModuleName,Id DESC);
END;
COMMIT;
