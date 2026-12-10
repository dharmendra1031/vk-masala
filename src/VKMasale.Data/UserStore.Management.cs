using System.Data;
using Microsoft.Data.SqlClient;

namespace VKMasale.Data;

public sealed record ManagedUser(int Id,string Username,string DisplayName,bool IsActive,bool IsSuperAdmin,DateTime? LastLoginUtc,string? RoleNames);
public sealed record UserPage(List<ManagedUser> Items,long Total);
public enum UserWriteResult { Saved, Duplicate, Missing, Forbidden, LastAdmin }

public sealed partial class UserStore
{
    public async Task<List<ManagedUser>> ListAsync(string? search,CancellationToken ct,int? id=null)
        => (await QueryUsersAsync(search,null,null,0,int.MaxValue,id,ct)).Items;

    public Task<UserPage> PageAsync(string? search,bool? active,int? roleId,int pageNumber,int pageSize,CancellationToken ct)
        => QueryUsersAsync(search,active,roleId,(pageNumber-1)*pageSize,pageSize,null,ct);

    private async Task<UserPage> QueryUsersAsync(string? search,bool? active,int? roleId,int skip,int take,int? id,CancellationToken ct)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var cmd=db.CreateCommand();
        const string filter="""
            FROM dbo.Users u
            WHERE (@id IS NULL OR u.Id=@id)
              AND (@search=N'' OR CHARINDEX(@search,u.Username)>0 OR CHARINDEX(@search,u.DisplayName)>0)
              AND (@active IS NULL OR u.IsActive=@active)
              AND (@role IS NULL OR EXISTS(SELECT 1 FROM dbo.UserRoles ur WHERE ur.UserId=u.Id AND ur.RoleId=@role))
            """;
        cmd.CommandText="SELECT COUNT_BIG(*) "+filter+";\n"+"""
            SELECT u.Id,u.Username,u.DisplayName,u.IsActive,
                CAST(CASE WHEN EXISTS(SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.Id=ur.RoleId
                    WHERE ur.UserId=u.Id AND r.Name=N'SuperAdmin') THEN 1 ELSE 0 END AS bit),u.LastLoginUtc,
                (SELECT STRING_AGG(CONVERT(nvarchar(max),CASE WHEN r.Name=N'SuperAdmin' THEN N'Super Admin' ELSE r.Name END),N', ') FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.Id=ur.RoleId WHERE ur.UserId=u.Id)
            """+"\n"+filter+" ORDER BY u.DisplayName,u.Username,u.Id OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY;";
        cmd.Parameters.Add("@search",SqlDbType.NVarChar,150).Value=search?.Trim()??"";
        cmd.Parameters.Add("@id",SqlDbType.Int).Value=(object?)id??DBNull.Value;
        cmd.Parameters.Add("@active",SqlDbType.Bit).Value=(object?)active??DBNull.Value;
        cmd.Parameters.Add("@role",SqlDbType.Int).Value=(object?)roleId??DBNull.Value;
        cmd.Parameters.Add("@skip",SqlDbType.Int).Value=skip;
        cmd.Parameters.Add("@take",SqlDbType.Int).Value=take;
        await using var reader=await cmd.ExecuteReaderAsync(ct);
        await reader.ReadAsync(ct);
        var total=reader.GetInt64(0);
        await reader.NextResultAsync(ct);
        var users=new List<ManagedUser>();
        while(await reader.ReadAsync(ct))
            users.Add(new(reader.GetInt32(0),reader.GetString(1),reader.GetString(2),
                reader.GetBoolean(3),reader.GetBoolean(4),reader.IsDBNull(5)?null:reader.GetDateTime(5),reader.IsDBNull(6)?null:reader.GetString(6)));
        return new UserPage(users,total);
    }

    public async Task<UserWriteResult> ManageAsync(int actorId,Guid actorStamp,string action,int id,
        string? username,string? displayName,string? hash,bool active,CancellationToken ct)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var tx=(SqlTransaction)await db.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        await using var cmd=db.CreateCommand();
        cmd.Transaction=tx;
        // Serialize all user-management writes; also lock the affected user against concurrent login.
        cmd.CommandText="""
            DECLARE @lock int;
            EXEC @lock=sys.sp_getapplock @Resource=N'VKMasale.UserAdministration',@LockMode='Exclusive',
                @LockOwner='Transaction',@LockTimeout=10000;
            IF @lock<0 THROW 50004,'User administration busy.',1;
            SELECT COUNT(*) FROM dbo.Users u WITH (UPDLOCK,HOLDLOCK)
            WHERE u.Id=@actor AND u.IsActive=1 AND u.SecurityStamp=@stamp AND EXISTS
              (SELECT 1 FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.Id=ur.RoleId
               WHERE ur.UserId=u.Id AND r.Name=N'SuperAdmin');
            """;
        cmd.Parameters.Add("@actor",SqlDbType.Int).Value=actorId;
        cmd.Parameters.Add("@stamp",SqlDbType.UniqueIdentifier).Value=actorStamp;
        if((int?)await cmd.ExecuteScalarAsync(ct)!=1) return UserWriteResult.Forbidden;
        cmd.Parameters.Clear();
        cmd.Parameters.Add("@id",SqlDbType.Int).Value=id;
        if(action!="create")
        {
            cmd.CommandText="SELECT COUNT(*) FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE Id=@id";
            if((int?)await cmd.ExecuteScalarAsync(ct)!=1) return UserWriteResult.Missing;
        }
        switch(action)
        {
            case "create":
                cmd.Parameters.Add("@name",SqlDbType.NVarChar,80).Value=username!;
                cmd.Parameters.Add("@normalized",SqlDbType.NVarChar,80).Value=username!.ToUpperInvariant();
                cmd.Parameters.Add("@display",SqlDbType.NVarChar,150).Value=displayName!;
                cmd.Parameters.Add("@hash",SqlDbType.NVarChar,512).Value=hash!;
                cmd.CommandText="""
                    IF EXISTS(SELECT 1 FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE NormalizedUsername=@normalized)
                        SELECT 0;
                    ELSE
                    BEGIN
                        INSERT dbo.Users(Username,NormalizedUsername,DisplayName,PasswordHash,IsActive)
                            VALUES(@name,@normalized,@display,@hash,0);
                        SELECT CONVERT(int,SCOPE_IDENTITY());
                    END;
                    """;
                id=(int?)await cmd.ExecuteScalarAsync(ct)??0;
                if(id==0) return UserWriteResult.Duplicate;
                break;
            case "edit":
                cmd.Parameters.Add("@display",SqlDbType.NVarChar,150).Value=displayName!;
                cmd.CommandText="UPDATE dbo.Users SET DisplayName=@display,SecurityStamp=NEWID() WHERE Id=@id";
                await cmd.ExecuteNonQueryAsync(ct);
                break;
            case "status":
                if(!active && id==actorId) return UserWriteResult.Forbidden;
                if(!active)
                {
                    cmd.CommandText="""
                        SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.Users u JOIN dbo.UserRoles ur ON ur.UserId=u.Id
                            JOIN dbo.Roles r ON r.Id=ur.RoleId WHERE u.Id=@id AND u.IsActive=1 AND r.Name=N'SuperAdmin')
                            AND NOT EXISTS(SELECT 1 FROM dbo.Users u WITH (UPDLOCK,HOLDLOCK)
                            JOIN dbo.UserRoles ur ON ur.UserId=u.Id JOIN dbo.Roles r ON r.Id=ur.RoleId
                            WHERE u.Id<>@id AND u.IsActive=1 AND r.Name=N'SuperAdmin') THEN 1 ELSE 0 END
                        """;
                    if((int?)await cmd.ExecuteScalarAsync(ct)==1) return UserWriteResult.LastAdmin;
                }
                cmd.Parameters.Add("@active",SqlDbType.Bit).Value=active;
                cmd.CommandText="UPDATE dbo.Users SET IsActive=@active,SecurityStamp=NEWID() WHERE Id=@id AND IsActive<>@active";
                await cmd.ExecuteNonQueryAsync(ct);
                break;
            case "reset":
                if(id==actorId) return UserWriteResult.Forbidden;
                cmd.Parameters.Add("@hash",SqlDbType.NVarChar,512).Value=hash!;
                cmd.CommandText="""
                    UPDATE dbo.Users SET PasswordHash=@hash,SecurityStamp=NEWID(),FailedAttempts=0,LockedUntilUtc=NULL
                    WHERE Id=@id
                    """;
                await cmd.ExecuteNonQueryAsync(ct);
                break;
            default: return UserWriteResult.Forbidden;
        }
        var auditAction=action switch { "create"=>"Create user","edit"=>"Edit user",
            "status"=>active?"Activate user":"Deactivate user","reset"=>"Reset password",_=>throw new InvalidOperationException() };
        await AuditLogStore.AppendAsync(db,tx,actorId,"Users",auditAction,id,"Success",ct);
        await tx.CommitAsync(ct);
        return UserWriteResult.Saved;
    }
}

public sealed record DashboardCounts(long? TotalUsers,long? ActiveUsers,long? TotalRoles);

public sealed partial class UserStore
{
    public async Task<DashboardCounts> ReadDashboardCountsAsync(bool includeUsers,bool includeRoles,CancellationToken ct)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var cmd=db.CreateCommand();
        cmd.CommandText="""
            SELECT CASE WHEN @users=1 THEN COUNT_BIG(*) END,
                   CASE WHEN @users=1 THEN COUNT_BIG(CASE WHEN IsActive=1 THEN 1 END) END,
                   CASE WHEN @roles=1 THEN (SELECT COUNT_BIG(*) FROM dbo.Roles) END
            FROM dbo.Users
            """;
        cmd.Parameters.Add("@users",SqlDbType.Bit).Value=includeUsers;
        cmd.Parameters.Add("@roles",SqlDbType.Bit).Value=includeRoles;
        await using var r=await cmd.ExecuteReaderAsync(ct);
        if(!await r.ReadAsync(ct)) throw new InvalidOperationException("Dashboard counts unavailable.");
        long? Count(int i)=>r.IsDBNull(i)?null:r.GetInt64(i);
        return new(Count(0),Count(1),Count(2));
    }
}
