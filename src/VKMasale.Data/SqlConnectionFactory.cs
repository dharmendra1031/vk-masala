using Microsoft.Data.SqlClient;

namespace VKMasale.Data;

public sealed class SqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    public SqlConnection CreateConnection() => new(_connectionString);

    public async Task<bool> CheckAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = connection.CreateCommand();
        command.CommandText = "SELECT 1";
        return (int?)await command.ExecuteScalarAsync(cancellationToken) == 1;
    }
}
