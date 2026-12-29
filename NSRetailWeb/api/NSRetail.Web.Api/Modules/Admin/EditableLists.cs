using NSRetail.Web.Api.Core;
using NSRetail.Web.Api.Modules.Reports;

namespace NSRetail.Web.Api.Modules.Admin;

/// <summary>A column of an Admin list. Only listed columns leave the server.</summary>
public record ListColumn(string Name, string Title, bool Hidden = false)
{
    /// <summary>The column of the procedure, when it has another name.</summary>
    public string? Source { get; init; }
    /// <summary>Shows the name that belongs to an id.</summary>
    public Dictionary<int, string>? Names { get; init; }
    /// <summary>Shows a number as Yes or No.</summary>
    public bool YesNo { get; init; }

    public static ListColumn[] Audit(string updatedDate = "UPDATEDDATE") =>
        [new("CREATEDBY", "Created By", true), new("CREATEDDATE", "Created Date", true), new("UPDATEDBY", "Updated By", true), new(updatedDate, "Updated Date", true)];
}

/// <summary>Turns the result of a procedure into a list for the grid of the web pages, with Excel export.</summary>
public class EditableLists(CurrentUser user, [FromKeyedServices("users")] ReportResults results)
{
    /// <param name="keep">Rows to show, as a test on the value of a column.</param>
    public ReportRun Show(string title, ResultTable all, ListColumn[] columns, (string Column, Func<object?, bool> Test)? keep = null)
    {
        int[] source = columns.Select(column => all.IndexOf(column.Source ?? column.Name) is var index and >= 0 ? index
            : throw new InvalidOperationException($"{title}: column {column.Source ?? column.Name} is missing.")).ToArray();
        int tested = keep is null ? -1 : all.IndexOf(keep.Value.Column);
        var rows = all.Rows.Where(row => keep is null || keep.Value.Test(row[tested]))
            .Select(row => columns.Select((column, index) => ValueOf(column, row[source[index]])).ToArray()).ToList();
        var types = columns.Select((column, index) => column.Names is not null ? typeof(string) : column.YesNo ? typeof(bool) : all.Columns[source[index]].Type).ToArray();
        var described = columns.Select((column, index) => new ReportColumn(column.Name, column.Title, ReportColumns.TypeName(types[index]), false,
            column.Hidden || column.Name.EndsWith("ID", StringComparison.Ordinal))).ToList();
        var table = new ResultTable(columns.Select((column, index) => new DataColumnInfo(column.Name, types[index])).ToList(), rows);
        return new ReportRun(results.Add(user.UserId, title, described, table, null), null, described, rows);
    }

    public Stream Excel(string resultId, ExportRequest request) => ReportExcel.Create(results.Find(resultId, user.UserId)
        ?? throw new UserException("This list is no longer held on the server. Refresh it, then export.", 410), request.Columns, request.Rows);

    private static object? ValueOf(ListColumn column, object? value) =>
        column.Names is not null ? value is int id ? column.Names.GetValueOrDefault(id) : null
        : column.YesNo ? value is not null && Convert.ToBoolean(value)
        : value;
}
