using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace VKMasale.Data;

public sealed record ManagedRole(int Id,string Name,bool IsInternal,bool IsSystem,int UserCount,int PermissionCount=0);
public sealed record RoleAssignment(ManagedUser User,List<ManagedRole> Roles,List<int> Selected);
public enum RoleWriteResult { Saved, Duplicate, Missing, Forbidden, InvalidRole }

public sealed partial class UserStore
{
    public async Task<List<ManagedRole>> ListRolesAsync(CancellationToken ct,bool includePermissionCount=false)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var cmd=db.CreateCommand();
        cmd.CommandText="""
            SELECT r.Id,r.Name,r.IsInternal,r.IsSystem,
                (SELECT COUNT(*) FROM dbo.UserRoles ur WHERE ur.RoleId=r.Id),
                CASE WHEN @counts=1 THEN (SELECT COUNT(*) FROM dbo.RolePermissions rp WHERE rp.RoleId=r.Id) ELSE 0 END
            FROM dbo.Roles r ORDER BY r.IsInternal DESC,r.Name,r.Id
            """;
        cmd.Parameters.Add("@counts",SqlDbType.Bit).Value=includePermissionCount;
        var roles=new List<ManagedRole>();
        await using var reader=await cmd.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))
            roles.Add(new(reader.GetInt32(0),reader.GetString(1),reader.GetBoolean(2),reader.GetBoolean(3),reader.GetInt32(4),reader.GetInt32(5)));
        return roles;
    }

    public async Task<RoleAssignment?> ReadAssignmentAsync(int id,CancellationToken ct)
    {
        var user=(await ListAsync(null,ct,id)).SingleOrDefault();
        if(user is null) return null;
        var roles=await ListRolesAsync(ct);
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT ur.RoleId FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.Id=ur.RoleId WHERE ur.UserId=@id AND r.IsInternal=1";
        cmd.Parameters.Add("@id",SqlDbType.Int).Value=id;
        var selected=new List<int>();
        await using var reader=await cmd.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct)) selected.Add(reader.GetInt32(0));
        return new(user,roles.Where(r=>r.IsInternal).ToList(),selected);
    }

    public async Task<RoleWriteResult> WriteRoleAsync(int actor,Guid stamp,int id,string? name,int[]? roleIds,CancellationToken ct)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var tx=(SqlTransaction)await db.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        await using var cmd=db.CreateCommand();
        cmd.Transaction=tx;
        // Shared lock with F005 protects concurrent deactivation and role removal.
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
        cmd.Parameters.Add("@actor",SqlDbType.Int).Value=actor;
        cmd.Parameters.Add("@stamp",SqlDbType.UniqueIdentifier).Value=stamp;
        if((int?)await cmd.ExecuteScalarAsync(ct)!=1) return RoleWriteResult.Forbidden;
        cmd.Parameters.Add("@id",SqlDbType.Int).Value=id;
        var auditAction=roleIds is not null?"Assign roles":id==0?"Create role":"Rename role";
        if(roleIds is null)
        {
            cmd.Parameters.Add("@name",SqlDbType.NVarChar,80).Value=name!;
            if(id!=0)
            {
                cmd.CommandText="SELECT IsSystem FROM dbo.Roles WITH (UPDLOCK,HOLDLOCK) WHERE Id=@id";
                var system=await cmd.ExecuteScalarAsync(ct);
                if(system is null) return RoleWriteResult.Missing;
                if((bool)system) return RoleWriteResult.Forbidden;
            }
            cmd.CommandText="SELECT COUNT(*) FROM dbo.Roles WITH (UPDLOCK,HOLDLOCK) WHERE UPPER(Name)=UPPER(@name) AND Id<>@id";
            if((int?)await cmd.ExecuteScalarAsync(ct)>0) return RoleWriteResult.Duplicate;
            if(id==0)
            {
                cmd.CommandText="INSERT dbo.Roles(Name,IsInternal,IsSystem) VALUES(@name,1,0); SELECT CONVERT(int,SCOPE_IDENTITY());";
                id=(int)(await cmd.ExecuteScalarAsync(ct))!;
            }
            else
            {
                cmd.CommandText="UPDATE dbo.Roles SET Name=@name WHERE Id=@id AND IsSystem=0";
                await cmd.ExecuteNonQueryAsync(ct);
            }
        }
        else
        {
            if(id==actor) return RoleWriteResult.Forbidden;
            cmd.CommandText="SELECT COUNT(*) FROM dbo.Users WITH (UPDLOCK,HOLDLOCK) WHERE Id=@id";
            if((int?)await cmd.ExecuteScalarAsync(ct)!=1) return RoleWriteResult.Missing;
            cmd.Parameters.Add("@roles",SqlDbType.NVarChar,-1).Value=JsonSerializer.Serialize(roleIds.Distinct().ToArray());
            cmd.CommandText="""
                SELECT COUNT(*) FROM OPENJSON(@roles) j
                LEFT JOIN dbo.Roles r ON r.Id=TRY_CONVERT(int,j.value) AND r.IsInternal=1
                WHERE r.Id IS NULL
                """;
            if((int?)await cmd.ExecuteScalarAsync(ct)>0) return RoleWriteResult.InvalidRole;
            // The active acting SuperAdmin cannot be modified, so at least one remains active.
            cmd.CommandText="""
                DELETE ur FROM dbo.UserRoles ur JOIN dbo.Roles r ON r.Id=ur.RoleId
                    WHERE ur.UserId=@id AND r.IsInternal=1;
                INSERT dbo.UserRoles(UserId,RoleId)
                    SELECT @id,r.Id FROM dbo.Roles r JOIN OPENJSON(@roles) j ON r.Id=TRY_CONVERT(int,j.value)
                    WHERE r.IsInternal=1;
                UPDATE dbo.Users SET SecurityStamp=NEWID() WHERE Id=@id;
                """;
            await cmd.ExecuteNonQueryAsync(ct);
        }
        await AuditLogStore.AppendAsync(db,tx,actor,"Roles",auditAction,id,"Success",ct);
        await tx.CommitAsync(ct);
        return RoleWriteResult.Saved;
    }
}
