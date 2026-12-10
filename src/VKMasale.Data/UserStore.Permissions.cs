using System.Data;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace VKMasale.Data;

public sealed record PermissionItem(int Id,string Code,string ModuleName,string ActionName);
public sealed record PermissionEditor(ManagedRole Role,List<PermissionItem> Permissions,HashSet<int> Selected);

public sealed partial class UserStore
{
    public async Task<List<string>> ReadPermissionsAsync(int id,Guid stamp,CancellationToken ct)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var cmd=db.CreateCommand();
        cmd.CommandText="""
            SELECT DISTINCT p.Code FROM dbo.Users u
            JOIN dbo.UserRoles ur ON ur.UserId=u.Id
            JOIN dbo.Roles r ON r.Id=ur.RoleId AND r.IsInternal=1
            JOIN dbo.RolePermissions rp ON rp.RoleId=r.Id
            JOIN dbo.Permissions p ON p.Id=rp.PermissionId
            WHERE u.Id=@id AND u.IsActive=1 AND u.SecurityStamp=@stamp
            """;
        cmd.Parameters.Add("@id",SqlDbType.Int).Value=id;
        cmd.Parameters.Add("@stamp",SqlDbType.UniqueIdentifier).Value=stamp;
        var result=new List<string>();
        await using var reader=await cmd.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct)) result.Add(reader.GetString(0));
        return result;
    }

    public async Task<PermissionEditor?> ReadRolePermissionsAsync(int id,CancellationToken ct)
    {
        var role=(await ListRolesAsync(ct)).SingleOrDefault(r=>r.Id==id && r.IsInternal && r.Name!="SuperAdmin");
        if(role is null) return null;
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var cmd=db.CreateCommand();
        cmd.CommandText="""
            SELECT p.Id,p.Code,p.ModuleName,p.ActionName,
              CAST(CASE WHEN rp.RoleId IS NULL THEN 0 ELSE 1 END AS bit)
            FROM dbo.Permissions p LEFT JOIN dbo.RolePermissions rp ON rp.PermissionId=p.Id AND rp.RoleId=@id
            ORDER BY p.ModuleName,p.Id
            """;
        cmd.Parameters.Add("@id",SqlDbType.Int).Value=id;
        var items=new List<PermissionItem>();
        var selected=new HashSet<int>();
        await using var reader=await cmd.ExecuteReaderAsync(ct);
        while(await reader.ReadAsync(ct))
        {
            var item=new PermissionItem(reader.GetInt32(0),reader.GetString(1),reader.GetString(2),reader.GetString(3));
            items.Add(item);
            if(reader.GetBoolean(4)) selected.Add(item.Id);
        }
        return new(role,items,selected);
    }

    public async Task<RoleWriteResult> SaveRolePermissionsAsync(int actor,Guid stamp,int id,int[] permissions,CancellationToken ct)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var tx=(SqlTransaction)await db.BeginTransactionAsync(IsolationLevel.Serializable,ct);
        await using var cmd=db.CreateCommand();
        cmd.Transaction=tx;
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
        cmd.CommandText="SELECT COUNT(*) FROM dbo.Roles WITH (UPDLOCK,HOLDLOCK) WHERE Id=@id AND IsInternal=1 AND Name<>N'SuperAdmin'";
        if((int?)await cmd.ExecuteScalarAsync(ct)!=1) return RoleWriteResult.InvalidRole;
        cmd.Parameters.Add("@permissions",SqlDbType.NVarChar,-1).Value=JsonSerializer.Serialize(permissions.Distinct().ToArray());
        cmd.CommandText="""
            SELECT COUNT(*) FROM OPENJSON(@permissions) j LEFT JOIN dbo.Permissions p
                ON p.Id=TRY_CONVERT(int,j.value) WHERE p.Id IS NULL
            """;
        if((int?)await cmd.ExecuteScalarAsync(ct)>0) return RoleWriteResult.InvalidRole;
        cmd.CommandText="""
            IF EXISTS(SELECT 1 FROM OPENJSON(@permissions) j JOIN dbo.Permissions p ON p.Id=TRY_CONVERT(int,j.value) WHERE p.Code='settings.edit')
              AND NOT EXISTS(SELECT 1 FROM OPENJSON(@permissions) j JOIN dbo.Permissions p ON p.Id=TRY_CONVERT(int,j.value) WHERE p.Code='settings.view')
                SELECT 0;
            ELSE SELECT 1;
            """;
        if((int?)await cmd.ExecuteScalarAsync(ct)!=1) return RoleWriteResult.InvalidRole;
        cmd.CommandText="""
            DELETE dbo.RolePermissions WHERE RoleId=@id;
            INSERT dbo.RolePermissions(RoleId,PermissionId)
                SELECT @id,p.Id FROM dbo.Permissions p JOIN OPENJSON(@permissions) j ON p.Id=TRY_CONVERT(int,j.value);
            UPDATE u SET SecurityStamp=NEWID() FROM dbo.Users u
                JOIN dbo.UserRoles ur ON ur.UserId=u.Id WHERE ur.RoleId=@id AND u.Id<>@actor;
            """;
        await cmd.ExecuteNonQueryAsync(ct);
        await AuditLogStore.AppendAsync(db,tx,actor,"Permissions","Update permissions",id,"Success",ct);
        await tx.CommitAsync(ct);
        return RoleWriteResult.Saved;
    }
}
