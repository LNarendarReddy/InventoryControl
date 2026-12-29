using System.Data;
using System.Data.Common;
using Dapper;
using Microsoft.Data.SqlClient;

namespace NSRetail.Web.Api.Core;

public record DataColumnInfo(string Name, Type Type);

/// <summary>A result set as rows of values. It avoids the constraints a DataTable infers while loading.</summary>
public class ResultTable(IReadOnlyList<DataColumnInfo> columns, List<object?[]> rows)
{
    public IReadOnlyList<DataColumnInfo> Columns { get; } = columns;
    public List<object?[]> Rows { get; } = rows;

    public int IndexOf(string name)
    {
        for (int i = 0; i < Columns.Count; i++)
            if (string.Equals(Columns[i].Name, name, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    public ResultTable Without(ISet<string> names)
    {
        var keep = Enumerable.Range(0, Columns.Count).Where(i => !names.Contains(Columns[i].Name)).ToArray();
        if (keep.Length == Columns.Count) return this;
        return new ResultTable(keep.Select(i => Columns[i]).ToList(),
            Rows.Select(row => Array.ConvertAll(keep, i => row[i])).ToList());
    }
}

public class Database
{
    private const int ReportTimeoutSeconds = 1800; // Same as ReportRepository in the Windows app.
    private readonly string connectionString;

    public Database(IConfiguration configuration)
    {
        connectionString = configuration.GetConnectionString("Warehouse") is { Length: > 0 } value ? value
            : throw new InvalidOperationException("ConnectionStrings:Warehouse is missing. Copy appsettings.Local.example.json to appsettings.Local.json and fill it in.");
        MainDatabase = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
    }

    public string MainDatabase { get; }

    /// <param name="database">A name from CONNECTIONINFO, or null for the current financial year.</param>
    public SqlConnection Connect(string? database = null) => new(database is null ? connectionString
        : new SqlConnectionStringBuilder(connectionString) { InitialCatalog = database }.ConnectionString);

    public async Task<ResultTable> ReadProcedureAsync(string procedure, object? parameters, string? database, CancellationToken cancel)
    {
        await using var connection = Connect(database);
        await using DbDataReader reader = await connection.ExecuteReaderAsync(new CommandDefinition(procedure, parameters,
            commandTimeout: ReportTimeoutSeconds, commandType: CommandType.StoredProcedure, cancellationToken: cancel));

        var table = await ReadTableAsync(reader, cancel);
        // An error raised after the first result set only surfaces when the rest is read.
        while (await reader.NextResultAsync(cancel)) { }
        return table;
    }

    /// <summary>Reads every result set of a procedure.</summary>
    public static async Task<List<ResultTable>> ReadSetsAsync(SqlConnection connection, string procedure, object? parameters,
        CancellationToken cancel, DbTransaction? transaction = null)
    {
        await using DbDataReader reader = await connection.ExecuteReaderAsync(new CommandDefinition(procedure, parameters, transaction,
            ReportTimeoutSeconds, CommandType.StoredProcedure, cancellationToken: cancel));
        var tables = new List<ResultTable>();
        do tables.Add(await ReadTableAsync(reader, cancel));
        while (await reader.NextResultAsync(cancel));
        return tables;
    }

    private static async Task<ResultTable> ReadTableAsync(DbDataReader reader, CancellationToken cancel)
    {
        var columns = Enumerable.Range(0, reader.FieldCount)
            .Select(i => new DataColumnInfo(reader.GetName(i), reader.GetFieldType(i))).ToList();
        var rows = new List<object?[]>();
        while (await reader.ReadAsync(cancel))
        {
            var values = new object[reader.FieldCount];
            reader.GetValues(values);
            rows.Add(Array.ConvertAll<object, object?>(values, value => value is DBNull ? null : value));
        }
        return new ResultTable(columns, rows);
    }
}