using ClosedXML.Excel;
using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports;

public static class ReportExcel
{
    private const int MaxRows = 1_048_576;

    /// <param name="columnNames">Visible columns, in the order on screen.</param>
    /// <param name="rowOrder">Filtered and sorted rows on screen, or null for all rows.</param>
    public static MemoryStream Create(StoredResult result, string[] columnNames, int[]? rowOrder)
    {
        var columns = columnNames.Select(result.Table.IndexOf).ToArray();
        if (columns.Length == 0 || columns.Contains(-1)) throw new UserException("The columns to export are not valid.");
        if (rowOrder is not null && rowOrder.Any(row => row < 0 || row >= result.Table.Rows.Count))
            throw new UserException("The rows to export are not valid.");
        int count = rowOrder?.Length ?? result.Table.Rows.Count;
        if (count + 2 > MaxRows) throw new UserException("Excel cannot hold this many rows. Use a shorter period or fewer options.");

        using var workbook = new XLWorkbook();
        var sheet = workbook.AddWorksheet("Report");
        for (int c = 0; c < columns.Length; c++)
        {
            sheet.Cell(1, c + 1).Value = result.Columns[columns[c]].Title;
            if (result.Columns[columns[c]] is { Type: "date", Name: var name })
                sheet.Column(c + 1).Style.DateFormat.Format = name == "PERIODOCITY" ? PeriodFormat(result.Periodicity) : "dd-MM-yyyy";
        }
        sheet.Row(1).Style.Font.Bold = true;

        sheet.Cell(2, 1).InsertData(Enumerable.Range(0, count).Select(i =>
        {
            var row = result.Table.Rows[rowOrder?[i] ?? i];
            return Array.ConvertAll(columns, c => row[c]);
        }));

        int totalRow = count + 2;
        for (int c = 0; c < columns.Length; c++)
            if (count > 0 && result.Columns[columns[c]].Total)
                sheet.Cell(totalRow, c + 1).FormulaA1 = $"SUBTOTAL(109,{sheet.Cell(2, c + 1).Address}:{sheet.Cell(totalRow - 1, c + 1).Address})";
        sheet.Row(totalRow).Style.Font.Bold = true;

        sheet.SheetView.FreezeRows(1);
        if (count > 0) sheet.Range(1, 1, totalRow - 1, columns.Length).SetAutoFilter();
        sheet.Columns(1, columns.Length).AdjustToContents(1, Math.Min(totalRow, 200), 8, 60);

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    private static string PeriodFormat(string? periodicity) => periodicity switch
    {
        "Hourly" => "dd-MM-yyyy hh:mm AM/PM",
        "Monthly" => "MMMM yyyy",
        "Yearly" => "yyyy",
        _ => "dd-MM-yyyy"
    };
}