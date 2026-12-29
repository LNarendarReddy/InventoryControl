using System.Data;
using Dapper;
using Microsoft.Data.SqlClient;
using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Admin;

/// <summary>What the Admin services share: running a save procedure, and checks of the entered values.</summary>
public static class AdminData
{
    /// <summary>Runs a procedure that returns the id, or a text that says why it was refused.</summary>
    public static async Task<int> SaveAsync(this SqlConnection connection, string procedure, object parameters, string noun)
    {
        string? answer;
        try
        {
            answer = Convert.ToString(await connection.ExecuteScalarAsync(procedure, parameters, commandTimeout: 600, commandType: CommandType.StoredProcedure));
        }
        catch (SqlException exception) when (exception.Number is 2601 or 2627)
        {
            throw new UserException($"This {noun} already exists.");
        }
        return int.TryParse(answer, out int id) ? id : throw new UserException(answer is { Length: > 0 } ? answer : $"The {noun} was not saved.");
    }

    /// <param name="table">Table, id column and condition are fixed texts in the code, never values of a request.</param>
    public static async Task CheckExistsAsync(this SqlConnection connection, string table, string idColumn, int id, string noun, string condition = "DELETEDDATE IS NULL")
    {
        if (await connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM dbo.{table} WHERE {idColumn} = @id AND {condition}", new { id }) == 0)
            throw new UserException($"This {noun} does not exist.", 404);
    }

    /// <summary>The Windows app means to refuse a name that is in use, but most of these tables have no rule for it.</summary>
    public static async Task CheckUniqueAsync(this SqlConnection connection, string table, string idColumn, string nameColumn, int id, string name, string noun)
    {
        // A name that does not change stays allowed, also when it is there twice already.
        if (await connection.ExecuteScalarAsync<int>($"""
            SELECT COUNT(*) FROM dbo.{table} WHERE {nameColumn} = @name AND {idColumn} <> @id AND DELETEDDATE IS NULL
                AND NOT EXISTS (SELECT 1 FROM dbo.{table} WHERE {idColumn} = @id AND {nameColumn} = @name)
            """, new { id, name }) > 0)
            throw new UserException($"This {noun} already exists.");
    }

    public static async Task<List<Entry>> EntriesAsync(this SqlConnection connection, string sql) => (await connection.QueryAsync<Entry>(sql)).ToList();

    public static Task<List<Entry>> StatesAsync(this SqlConnection connection) =>
        connection.EntriesAsync("SELECT STATEID AS Id, CAST(STATENAME AS varchar(200)) AS Name FROM dbo.TBLSTATE ORDER BY STATENAME");

    public static string Text(string? value, string label, int maxLength)
    {
        string text = value?.Trim() ?? "";
        if (text.Length == 0) throw new UserException($"Please enter {label}.");
        return text.Length <= maxLength ? text : throw new UserException($"{label} can have at most {maxLength} characters.");
    }

    public static string? OptionalText(string? value, string label, int maxLength) => string.IsNullOrWhiteSpace(value) ? null : Text(value, label, maxLength);

    public static decimal Number(decimal? value, string label, decimal highest) => value is not decimal number ? throw new UserException($"Please enter {label}.")
        : number >= 0 && number <= highest ? number : throw new UserException($"{label} must be from 0 to {highest}.");

    public static int Picked(int? value, string label) => value is > 0 ? value.Value : throw new UserException($"Please select {label}.");
}
