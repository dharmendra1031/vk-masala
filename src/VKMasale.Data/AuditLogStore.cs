using System.Data;
using Microsoft.Data.SqlClient;

namespace VKMasale.Data;

public sealed record AuditEntry(long Id,DateTime OccurredUtc,int? ActorUserId,string? Username,
    string ModuleName,string ActionName,int? TargetId,string Outcome);

public sealed class AuditLogStore(SqlConnectionFactory factory)
{
    // Use the caller's existing transaction so successful mutations cannot commit without their audit entry.
    public static async Task AppendAsync(SqlConnection db,SqlTransaction tx,int? actorId,
        string module,string action,int? targetId,string outcome,CancellationToken ct)
    {
        await using var cmd=db.CreateCommand();
        cmd.Transaction=tx;
        cmd.CommandText="""
            INSERT dbo.AuditLogs(ActorUserId,ModuleName,ActionName,TargetId,Outcome)
            VALUES(@actor,@module,@action,@target,@outcome)
            """;
        cmd.Parameters.Add("@actor",SqlDbType.Int).Value=(object?)actorId??DBNull.Value;
        cmd.Parameters.Add("@module",SqlDbType.NVarChar,80).Value=module;
        cmd.Parameters.Add("@action",SqlDbType.NVarChar,80).Value=action;
        cmd.Parameters.Add("@target",SqlDbType.Int).Value=(object?)targetId??DBNull.Value;
        cmd.Parameters.Add("@outcome",SqlDbType.VarChar,12).Value=outcome;
        await cmd.ExecuteNonQueryAsync(ct);
    }

    public async Task<List<AuditEntry>> ReadAsync(string? module,string? outcome,int? actorId,
        long? beforeId,CancellationToken ct)
    {
        await using var db=factory.CreateConnection();
        await db.OpenAsync(ct);
        await using var cmd=db.CreateCommand();
        cmd.CommandText="""
            SELECT TOP(101) a.Id,a.OccurredUtc,a.ActorUserId,u.Username,a.ModuleName,a.ActionName,a.TargetId,a.Outcome
            FROM dbo.AuditLogs a LEFT JOIN dbo.Users u ON u.Id=a.ActorUserId
            WHERE (@module IS NULL OR a.ModuleName=@module)
              AND (@outcome IS NULL OR a.Outcome=@outcome)
              AND (@actor IS NULL OR a.ActorUserId=@actor)
              AND (@before IS NULL OR a.Id<@before)
            ORDER BY a.Id DESC
            """;
        cmd.Parameters.Add("@module",SqlDbType.NVarChar,80).Value=(object?)module??DBNull.Value;
        cmd.Parameters.Add("@outcome",SqlDbType.VarChar,12).Value=(object?)outcome??DBNull.Value;
        cmd.Parameters.Add("@actor",SqlDbType.Int).Value=(object?)actorId??DBNull.Value;
        cmd.Parameters.Add("@before",SqlDbType.BigInt).Value=(object?)beforeId??DBNull.Value;
        var rows=new List<AuditEntry>();
        await using var r=await cmd.ExecuteReaderAsync(ct);
        while(await r.ReadAsync(ct))
            rows.Add(new(r.GetInt64(0),r.GetDateTime(1),r.IsDBNull(2)?null:r.GetInt32(2),r.IsDBNull(3)?null:r.GetString(3),
                r.GetString(4),r.GetString(5),r.IsDBNull(6)?null:r.GetInt32(6),r.GetString(7)));
        return rows;
    }
}
