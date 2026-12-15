using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace OTMS.Blazor.Data;

/// <summary>
/// Thin Dapper wrapper over the OTMS_Blazor SQL Server database.
/// A new connection is opened per call so the service is safe to use as a singleton.
/// </summary>
public sealed class Db
{
    private readonly string _connectionString;

    public Db(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("OTMS_Blazor")
            ?? throw new InvalidOperationException("Connection string 'OTMS_Blazor' is not configured.");
    }

    public string ConnectionString => _connectionString;

    public async Task<SqlConnection> OpenAsync(CancellationToken ct = default)
    {
        var conn = new SqlConnection(_connectionString);
        await conn.OpenAsync(ct);
        return conn;
    }

    public async Task<List<T>> QueryAsync<T>(string sql, object? param = null,
        CommandType commandType = CommandType.Text, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct);
        var rows = await conn.QueryAsync<T>(new CommandDefinition(sql, param, commandType: commandType, cancellationToken: ct));
        return rows.AsList();
    }

    public async Task<T?> FirstAsync<T>(string sql, object? param = null,
        CommandType commandType = CommandType.Text, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct);
        return await conn.QueryFirstOrDefaultAsync<T>(
            new CommandDefinition(sql, param, commandType: commandType, cancellationToken: ct));
    }

    public async Task<int> ExecuteAsync(string sql, object? param = null,
        CommandType commandType = CommandType.Text, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct);
        return await conn.ExecuteAsync(new CommandDefinition(sql, param, commandType: commandType, cancellationToken: ct));
    }

    public async Task<object?> ScalarAsync(string sql, object? param = null,
        CommandType commandType = CommandType.Text, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct);
        return await conn.ExecuteScalarAsync(new CommandDefinition(sql, param, commandType: commandType, cancellationToken: ct));
    }

    public async Task<List<Row>> QueryRowsAsync(string sql, object? param = null,
        CommandType commandType = CommandType.Text, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct);
        var result = await conn.QueryAsync(new CommandDefinition(sql, param, commandType: commandType, cancellationToken: ct));
        var list = new List<Row>();
        foreach (var item in result)
        {
            var row = new Row();
            if (item is IDictionary<string, object> dict)
            {
                foreach (var kv in dict)
                    row[kv.Key] = kv.Value is DBNull ? null : kv.Value;
            }
            list.Add(row);
        }
        return list;
    }

    public async Task<Row?> QueryFirstRowAsync(string sql, object? param = null,
        CommandType commandType = CommandType.Text, CancellationToken ct = default)
    {
        var rows = await QueryRowsAsync(sql, param, commandType, ct);
        return rows.Count > 0 ? rows[0] : null;
    }

    public async Task<DataTable> QueryTableAsync(string sql, object? param = null,
        CommandType commandType = CommandType.Text, CancellationToken ct = default)
    {
        await using var conn = await OpenAsync(ct);
        using var cmd = new SqlCommand(sql, conn) { CommandType = commandType };
        if (param is not null)
        {
            foreach (var prop in param.GetType().GetProperties())
            {
                var value = prop.GetValue(param) ?? DBNull.Value;
                cmd.Parameters.AddWithValue("@" + prop.Name, value);
            }
        }
        using var adapter = new SqlDataAdapter(cmd);
        var table = new DataTable();
        await Task.Run(() => adapter.Fill(table), ct);
        return table;
    }
}

/// <summary>Convenient case-insensitive row wrapper used by the list/report pages.</summary>
public sealed class Row : Dictionary<string, object?>
{
    public Row() : base(StringComparer.OrdinalIgnoreCase) { }

    public string S(string key)
    {
        if (!TryGetValue(key, out var v) || v is null) return string.Empty;
        return Convert.ToString(v) ?? string.Empty;
    }

    public int I(string key)
    {
        if (!TryGetValue(key, out var v) || v is null) return 0;
        return int.TryParse(Convert.ToString(v), out var i) ? i : 0;
    }

    public long L(string key)
    {
        if (!TryGetValue(key, out var v) || v is null) return 0;
        return long.TryParse(Convert.ToString(v), out var i) ? i : 0;
    }

    public DateTime? D(string key)
    {
        if (!TryGetValue(key, out var v) || v is null) return null;
        if (v is DateTime dt) return dt;
        return DateTime.TryParse(Convert.ToString(v), out var parsed) ? parsed : null;
    }

    public string DateStr(string key, string format = "dd-MMM-yyyy")
        => D(key)?.ToString(format) ?? string.Empty;
}
