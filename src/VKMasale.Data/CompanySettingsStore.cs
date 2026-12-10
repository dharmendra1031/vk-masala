using System.Data;
using Microsoft.Data.SqlClient;
using VKMasale.Core;

namespace VKMasale.Data;

public sealed class CompanySettingsStore(SqlConnectionFactory factory)
{
    public async Task<(CompanySettings Settings, byte[]? Logo, string? LogoType)> ReadAsync(CancellationToken ct)
    {
        await using var connection = factory.CreateConnection();
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT c.CompanyName,c.Address,c.GstNumber,c.ContactNumber,c.Email,
                   a.DefaultLanguage,a.DateFormat,a.FinancialYearStartMonth,c.Logo,c.LogoType
            FROM dbo.CompanySettings c JOIN dbo.AppSettings a ON a.Id=c.Id WHERE c.Id=1
            """;
        await using var r = await command.ExecuteReaderAsync(ct);
        if (!await r.ReadAsync(ct)) throw new InvalidOperationException("Settings schema is not initialized.");
        string? Optional(int i) => r.IsDBNull(i) ? null : r.GetString(i);
        return (new CompanySettings {
            CompanyName=r.GetString(0), Address=Optional(1), GstNumber=Optional(2),
            ContactNumber=Optional(3), Email=Optional(4), DefaultLanguage=r.GetString(5),
            DateFormat=r.GetString(6), FinancialYearStartMonth=r.GetByte(7)
        }, r.IsDBNull(8) ? null : r.GetFieldValue<byte[]>(8), Optional(9));
    }

    public async Task<(string Name,bool HasLogo)> ReadBrandingAsync(CancellationToken ct)
    {
        await using var connection=factory.CreateConnection();
        await connection.OpenAsync(ct);
        await using var cmd=connection.CreateCommand();
        cmd.CommandText="SELECT CompanyName, CAST(CASE WHEN Logo IS NULL THEN 0 ELSE 1 END AS bit) FROM dbo.CompanySettings WHERE Id=1";
        await using var r=await cmd.ExecuteReaderAsync(ct);
        if(!await r.ReadAsync(ct)) throw new InvalidOperationException("Company settings are not initialized.");
        return (r.GetString(0),r.GetBoolean(1));
    }

    public async Task<(byte[]? Bytes,string? Type)> ReadLogoAsync(CancellationToken ct)
    {
        await using var connection=factory.CreateConnection();
        await connection.OpenAsync(ct);
        await using var cmd=connection.CreateCommand();
        cmd.CommandText="SELECT Logo,LogoType FROM dbo.CompanySettings WHERE Id=1";
        await using var r=await cmd.ExecuteReaderAsync(ct);
        if(!await r.ReadAsync(ct) || r.IsDBNull(0) || r.IsDBNull(1)) return (null,null);
        return (r.GetFieldValue<byte[]>(0),r.GetString(1));
    }

    public async Task SaveAsync(CompanySettings model, byte[]? logo, string? logoType, bool removeLogo, int actorId, CancellationToken ct)
    {
        await using var connection = factory.CreateConnection();
        await connection.OpenAsync(ct);
        await using var tx = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        await using var command = connection.CreateCommand();
        command.Transaction = tx;
        command.CommandText = """
            UPDATE dbo.CompanySettings SET CompanyName=@name, Address=@address, GstNumber=@gst,
                ContactNumber=@phone, Email=@email,
                Logo=CASE WHEN @changeLogo=1 THEN @logo ELSE Logo END,
                LogoType=CASE WHEN @changeLogo=1 THEN @logoType ELSE LogoType END WHERE Id=1;
            IF @@ROWCOUNT<>1 THROW 50001,'Company settings missing.',1;
            UPDATE dbo.AppSettings SET DefaultLanguage=@language,DateFormat=@format,
                FinancialYearStartMonth=@month WHERE Id=1;
            IF @@ROWCOUNT<>1 THROW 50002,'Application settings missing.',1;
            """;
        void Add(string name, SqlDbType type, int size, object? value) =>
            command.Parameters.Add(name,type,size).Value=value ?? DBNull.Value;
        Add("@name",SqlDbType.NVarChar,150,model.CompanyName.Trim());
        Add("@address",SqlDbType.NVarChar,500,model.Address?.Trim());
        Add("@gst",SqlDbType.VarChar,15,model.GstNumber);
        Add("@phone",SqlDbType.NVarChar,25,model.ContactNumber?.Trim());
        Add("@email",SqlDbType.NVarChar,254,model.Email?.Trim());
        Add("@language",SqlDbType.VarChar,2,model.DefaultLanguage);
        Add("@format",SqlDbType.VarChar,10,model.DateFormat);
        Add("@month",SqlDbType.TinyInt,1,(byte)model.FinancialYearStartMonth);
        Add("@changeLogo",SqlDbType.Bit,1,removeLogo || logo is not null);
        Add("@logo",SqlDbType.VarBinary,-1,logo);
        Add("@logoType",SqlDbType.VarChar,20,logoType);
        await command.ExecuteNonQueryAsync(ct);
        await AuditLogStore.AppendAsync(connection,tx,actorId,"Settings","Update settings",1,"Success",ct);
        await tx.CommitAsync(ct);
    }
}
