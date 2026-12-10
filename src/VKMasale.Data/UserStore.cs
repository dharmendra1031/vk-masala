using System.Data;
using Microsoft.Data.SqlClient;

namespace VKMasale.Data;

public sealed record LoginUser(int Id, string Username, string DisplayName, string PasswordHash,
    bool IsActive, int FailedAttempts, DateTime? LockedUntilUtc, Guid SecurityStamp, bool IsSuperAdmin, bool HasInternalRole);

public sealed partial class UserStore(SqlConnectionFactory factory)
{
    public async Task<bool> BootstrapAsync(string username, string hash, CancellationToken ct = default)
    {
        await using var db = factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var tx = (SqlTransaction)await db.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        await using var cmd = db.CreateCommand();
        cmd.Transaction=tx;
        cmd.CommandText="""
            IF EXISTS (SELECT 1 FROM dbo.Users WITH (UPDLOCK,HOLDLOCK))
                SELECT CAST(0 AS int);
            ELSE
            BEGIN
                INSERT dbo.Users(Username,NormalizedUsername,DisplayName,PasswordHash)
                    VALUES(@name,@normalized,N'Super Admin',@hash);
                DECLARE @id int=CONVERT(int,SCOPE_IDENTITY());
                INSERT dbo.UserRoles(UserId,RoleId) SELECT @id,Id FROM dbo.Roles WHERE Name=N'SuperAdmin';
                IF @@ROWCOUNT<>1 THROW 50003,'SuperAdmin role missing.',1;
                SELECT @id;
            END;
            """;
        cmd.Parameters.Add("@name",SqlDbType.NVarChar,80).Value=username;
        cmd.Parameters.Add("@normalized",SqlDbType.NVarChar,80).Value=username.ToUpperInvariant();
        cmd.Parameters.Add("@hash",SqlDbType.NVarChar,512).Value=hash;
        var result=(int?)await cmd.ExecuteScalarAsync(ct)??0;
        if(result>0) await AuditLogStore.AppendAsync(db,tx,result,"Authentication","Bootstrap",result,"Success",ct);
        await tx.CommitAsync(ct);
        return result>0;
    }

    public async Task<LoginUser?> LoginAsync(string normalized, Func<LoginUser?,bool> verify, CancellationToken ct)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var tx=(SqlTransaction)await db.BeginTransactionAsync(ct);
        await using var cmd=db.CreateCommand();
        cmd.Transaction=tx;
        cmd.CommandText="""
            SELECT u.Id,u.Username,u.DisplayName,u.PasswordHash,u.IsActive,u.FailedAttempts,
                u.LockedUntilUtc,u.SecurityStamp,
                CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.Id=ur.RoleId
                    WHERE ur.UserId=u.Id AND r.Name=N'SuperAdmin') THEN 1 ELSE 0 END AS bit),
                CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.Id=ur.RoleId WHERE ur.UserId=u.Id AND r.IsInternal=1) THEN 1 ELSE 0 END AS bit)
            FROM dbo.Users u WITH (UPDLOCK,ROWLOCK) WHERE u.NormalizedUsername=@normalized
            """;
        cmd.Parameters.Add("@normalized",SqlDbType.NVarChar,80).Value=normalized;
        LoginUser? user=null;
        await using(var r=await cmd.ExecuteReaderAsync(ct))
        {
            if(await r.ReadAsync(ct))
                user=new(r.GetInt32(0),r.GetString(1),r.GetString(2),r.GetString(3),r.GetBoolean(4),
                    r.GetInt32(5),r.IsDBNull(6)?null:r.GetDateTime(6),r.GetGuid(7),r.GetBoolean(8),r.GetBoolean(9));
        }
        var now=DateTime.UtcNow;
        var valid=verify(user);
        if(user is null || !user.IsActive || !user.HasInternalRole || user.LockedUntilUtc>now)
        {
            await AuditLogStore.AppendAsync(db,tx,user?.Id,"Authentication","Login",user?.Id,"Denied",ct);
            await tx.CommitAsync(ct);
            return null;
        }
        cmd.Parameters.Clear();
        cmd.Parameters.Add("@id",SqlDbType.Int).Value=user.Id;
        if(!valid)
        {
            var failures=user.LockedUntilUtc.HasValue ? 1 : Math.Min(5,user.FailedAttempts+1);
            cmd.CommandText="UPDATE dbo.Users SET FailedAttempts=@failures,LockedUntilUtc=@locked WHERE Id=@id";
            cmd.Parameters.Add("@failures",SqlDbType.Int).Value=failures;
            cmd.Parameters.Add("@locked",SqlDbType.DateTime2).Value=failures>=5 ? now.AddMinutes(15) : (object)DBNull.Value;
            await cmd.ExecuteNonQueryAsync(ct);
            await AuditLogStore.AppendAsync(db,tx,user.Id,"Authentication","Login",user.Id,"Denied",ct);
            await tx.CommitAsync(ct);
            return null;
        }
        // One active admin session per account until device/session management is implemented.
        var stamp=Guid.NewGuid();
        cmd.CommandText="UPDATE dbo.Users SET FailedAttempts=0,LockedUntilUtc=NULL,LastLoginUtc=SYSUTCDATETIME(),SecurityStamp=@stamp WHERE Id=@id";
        cmd.Parameters.Add("@stamp",SqlDbType.UniqueIdentifier).Value=stamp;
        await cmd.ExecuteNonQueryAsync(ct);
        await AuditLogStore.AppendAsync(db,tx,user.Id,"Authentication","Login",user.Id,"Success",ct);
        await tx.CommitAsync(ct);
        return user with { SecurityStamp=stamp };
    }

    public async Task<bool> IsSessionValidAsync(int id,Guid stamp,CancellationToken ct)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var cmd=db.CreateCommand();
        cmd.CommandText="""
            SELECT COUNT(*) FROM dbo.Users u WHERE u.Id=@id AND u.SecurityStamp=@stamp AND u.IsActive=1
                AND EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.Id=ur.RoleId
                    WHERE ur.UserId=u.Id AND r.IsInternal=1)
            """;
        cmd.Parameters.Add("@id",SqlDbType.Int).Value=id;
        cmd.Parameters.Add("@stamp",SqlDbType.UniqueIdentifier).Value=stamp;
        return (int?)await cmd.ExecuteScalarAsync(ct)==1;
    }

    public async Task<bool> ChangeOwnPasswordAsync(int id,Guid stamp,Func<string,bool> verify,string newHash,CancellationToken ct)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var tx=(SqlTransaction)await db.BeginTransactionAsync(ct);
        await using var cmd=db.CreateCommand();
        cmd.Transaction=tx;
        cmd.CommandText="SELECT PasswordHash FROM dbo.Users WITH (UPDLOCK,ROWLOCK) WHERE Id=@id AND SecurityStamp=@stamp AND IsActive=1";
        cmd.Parameters.Add("@id",SqlDbType.Int).Value=id;
        cmd.Parameters.Add("@stamp",SqlDbType.UniqueIdentifier).Value=stamp;
        if(await cmd.ExecuteScalarAsync(ct) is not string hash) return false;
        if(!verify(hash))
        {
            await AuditLogStore.AppendAsync(db,tx,id,"Authentication","Change password",id,"Denied",ct);
            await tx.CommitAsync(ct);
            return false;
        }
        cmd.CommandText="UPDATE dbo.Users SET PasswordHash=@hash,SecurityStamp=NEWID(),FailedAttempts=0,LockedUntilUtc=NULL WHERE Id=@id AND SecurityStamp=@stamp";
        cmd.Parameters.Add("@hash",SqlDbType.NVarChar,512).Value=newHash;
        if(await cmd.ExecuteNonQueryAsync(ct)!=1) return false;
        await AuditLogStore.AppendAsync(db,tx,id,"Authentication","Change password",id,"Success",ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task RevokeAsync(int id,Guid stamp,CancellationToken ct)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var tx=(SqlTransaction)await db.BeginTransactionAsync(ct);
        await using var cmd=db.CreateCommand();
        cmd.Transaction=tx;
        cmd.CommandText="UPDATE dbo.Users SET SecurityStamp=NEWID() WHERE Id=@id AND SecurityStamp=@stamp";
        cmd.Parameters.Add("@id",SqlDbType.Int).Value=id;
        cmd.Parameters.Add("@stamp",SqlDbType.UniqueIdentifier).Value=stamp;
        if(await cmd.ExecuteNonQueryAsync(ct)==1)
            await AuditLogStore.AppendAsync(db,tx,id,"Authentication","Logout",id,"Success",ct);
        await tx.CommitAsync(ct);
    }
}
