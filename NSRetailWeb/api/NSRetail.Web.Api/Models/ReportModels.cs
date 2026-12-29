using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using NSRetail.Web.Api.Modules.Reports;

namespace NSRetail.Web.Api.Models;

/// <summary>An entry of the report list.</summary>
public record MenuItem(string Id, string Title, bool Available, List<MenuItem> Children);

/// <summary>What the report screen needs before the first search: filters, F3 options and lists.</summary>
public record ReportDefinition(string Id, string Title, string? Note, string? Mode, List<ReportFilter> Filters,
    List<ReportInclude> Includes, List<ReportChoice> Branches, List<ReportChoice> Categories);
public record ReportFilter(string Id, string Label, string Kind, bool Required, int DefaultDays, string[] Periods, bool AdjustsDates, List<FilterOption> Options);
public record ReportInclude(string Id, string Title, bool Default);
public record ReportChoice(int Id, string Name, bool Ticked);

/// <summary>The selection on the report screen.</summary>
public class ReportInput
{
    public DateOnly? AsOnDate { get; init; }
    public DateOnly? FromDate { get; init; }
    public DateOnly? ToDate { get; init; }
    public string? Periodicity { get; init; }
    public int[] Branches { get; init; } = [];
    public int[] Categories { get; init; } = [];
    public int? ItemId { get; init; }
    public int? ItemCodeId { get; init; }
    /// <summary>Selected entries of the Choice and Choices filters, by filter id.</summary>
    public Dictionary<string, int[]> Choices { get; init; } = [];
    public bool Running { get; init; }
    public string[] Includes { get; init; } = [];

    // Only for reports that ask for these dates, so the framework must not read them while it checks the request.
    [ValidateNever] public DateTime From => FromDate!.Value.ToDateTime(TimeOnly.MinValue);
    [ValidateNever] public DateTime To => ToDate!.Value.ToDateTime(TimeOnly.MinValue);
    public bool Has(string include) => Includes.Contains(include);
    public int[] Chosen(string filter) => Choices.GetValueOrDefault(filter) ?? [];
}

public record ReportColumn(string Name, string Title, string Type, bool Total, bool Hidden);
public record ReportRun(string ResultId, string? Periodicity, List<ReportColumn> Columns, List<object?[]> Rows);

/// <param name="Columns">Visible columns, in the order on screen.</param>
/// <param name="Rows">Filtered and sorted rows on screen, or null for all rows.</param>
public record ExportRequest(string[] Columns, int[]? Rows);
