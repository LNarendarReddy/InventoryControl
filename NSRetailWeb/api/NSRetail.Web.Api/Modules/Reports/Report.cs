using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports;

/// <summary>An F3 option. Columns are left out of the result when it is not ticked.</summary>
public record IncludeOption(string Id, string Title, string[] Columns, bool Default = false, bool IsParameter = true);

/// <summary>Processed or running transactions, as in ucClosureMode of the Windows app.</summary>
public record ClosureMode(string Name);

/// <summary>Choice picks one entry of a list, Choices any number of them. The entries come from Report.OptionsAsync.</summary>
public enum FilterKind { Date, Period, Branches, Categories, Item, Choice, Choices }

/// <param name="Hint">Shown under the report title while this entry is selected.</param>
/// <param name="Branches">Limits the Branch list to these while this entry is selected.</param>
public record FilterOption(int Id, string Name, bool Ticked = false, string? Hint = null, int[]? Branches = null);

public record Filter(string Id, string Label, FilterKind Kind, bool Required = true)
{
    /// <summary>Default for a date filter, in days from today.</summary>
    public int DefaultDays { get; init; }
    public string[] Periods { get; init; } = [];
    /// <summary>Moves From and To Date to whole months or years when the period changes.</summary>
    public bool AdjustsDates { get; init; }
}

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

    public DateTime From => FromDate!.Value.ToDateTime(TimeOnly.MinValue);
    public DateTime To => ToDate!.Value.ToDateTime(TimeOnly.MinValue);
    public bool Has(string include) => Includes.Contains(include);
    public int[] Chosen(string filter) => Choices.GetValueOrDefault(filter) ?? [];
}

public record ReportContext(Database Database, LookupService Lookups, CurrentUser User, HashSet<string> Access, CancellationToken Cancel);

/// <summary>
/// One report. A new report is a class that lists its filters, F3 options and column names, and calls its
/// stored procedure. The screen, totals, layout and Excel export are shared.
/// </summary>
public abstract class Report
{
    private static readonly int[] NotTickedBranches = [91, 92, 97, 100, 103];
    private static readonly int[] NotTickedCategories = [18];

    /// <summary>Id of its entry in ReportMenu.json.</summary>
    public abstract string Id { get; }
    public abstract string Title { get; }
    public abstract IReadOnlyList<Filter> Filters { get; }
    public virtual IReadOnlyList<IncludeOption> Includes => [];
    public virtual ClosureMode? Mode => null;
    public virtual string? Note => null;
    public virtual IReadOnlyDictionary<string, string> Headers => new Dictionary<string, string>();
    public virtual ISet<string> NotTotalled => new HashSet<string>();

    /// <summary>Column titles that depend on the filters.</summary>
    public virtual IReadOnlyDictionary<string, string> HeadersFor(ReportInput input) => Headers;
    public virtual ISet<string> HiddenColumns(ReportInput input) => new HashSet<string>();
    /// <summary>Entries of a Choice or Choices filter.</summary>
    public virtual Task<List<FilterOption>> OptionsAsync(string filter, ReportContext context) =>
        throw new InvalidOperationException($"{Id} has no entries for the filter {filter}.");
    public virtual async Task<List<Branch>> BranchesAsync(ReportContext context) =>
        await context.Lookups.BranchesAsync(context.User.Database, includeDeleted: true);
    public virtual bool IsBranchTicked(Branch branch) => !NotTickedBranches.Contains(branch.Id);
    public virtual bool IsCategoryTicked(Category category) => !NotTickedCategories.Contains(category.Id);

    protected abstract Task<ResultTable> ReadAsync(ReportInput input, ReportContext context);

    public virtual async Task<List<Category>> CategoriesAsync(ReportContext context) =>
        (await context.Lookups.CategoriesAsync(context.User.Database)).Where(category => category.Name != "ALL").ToList();

    public async Task<ResultTable> RunAsync(ReportInput input, ReportContext context)
    {
        await ValidateAsync(input, context);
        var result = await ReadAsync(input, context);
        return result.Without(Includes.Where(option => !input.Has(option.Id)).SelectMany(option => option.Columns)
            .ToHashSet(StringComparer.OrdinalIgnoreCase));
    }

    private async Task ValidateAsync(ReportInput input, ReportContext context)
    {
        foreach (var filter in Filters)
        {
            bool missing = filter.Kind switch
            {
                FilterKind.Date => (filter.Id switch { "asOnDate" => input.AsOnDate, "fromDate" => input.FromDate, _ => input.ToDate }) is null,
                FilterKind.Period => string.IsNullOrEmpty(input.Periodicity),
                FilterKind.Branches => input.Branches.Length == 0,
                FilterKind.Categories => input.Categories.Length == 0,
                FilterKind.Choice or FilterKind.Choices => input.Chosen(filter.Id).Length == 0,
                _ => input.ItemId is null
            };
            if (missing && filter.Required) throw new UserException($"Please select {filter.Label}.");
            if (filter.Kind == FilterKind.Period && !filter.Periods.Contains(input.Periodicity))
                throw new UserException("That period is not available in this report.");
        }
        if (input.FromDate > input.ToDate) throw new UserException("From Date must be on or before To Date.");
        if (input.Includes.Except(Includes.Select(option => option.Id)).Any())
            throw new UserException("An unknown option was sent for this report.");
        if (input.Running && Mode is null) throw new UserException("This report has no running view.");

        // The server decides which branches a report may read. The list sent by the browser is never trusted.
        var allowed = (await BranchesAsync(context)).Select(branch => branch.Id).ToHashSet();
        if (input.Branches.Any(id => !allowed.Contains(id)))
            throw new UserException("You do not have access to one of the selected branches.", 403);
        foreach (var filter in Filters.Where(filter => filter.Kind is FilterKind.Choice or FilterKind.Choices))
        {
            var chosen = input.Chosen(filter.Id);
            var options = (await OptionsAsync(filter.Id, context)).Where(option => chosen.Contains(option.Id)).ToList();
            if (options.Count != chosen.Length || (filter.Kind == FilterKind.Choice && chosen.Length > 1))
                throw new UserException($"The selection for {filter.Label} is not valid.");
            if (options.Any(option => option.Branches is not null && input.Branches.Except(option.Branches).Any()))
                throw new UserException("One of the selected branches is not available for this view.");
        }
        if (Filters.Any(filter => filter.Kind == FilterKind.Categories)
            && input.Categories.Except((await CategoriesAsync(context)).Select(category => category.Id)).Any())
            throw new UserException("One of the selected categories does not exist.");
    }

    /// <summary>F3 options that the stored procedure takes as parameters.</summary>
    protected Dictionary<string, object?> IncludeParameters(ReportInput input) => Includes.Where(option => option.IsParameter)
        .ToDictionary(option => option.Id, option => (object?)input.Has(option.Id));

    protected static string Join(IEnumerable<int> ids, int maxLength = int.MaxValue)
    {
        string value = string.Join(",", ids.Distinct());
        // A longer list would be cut by the procedure's parameter and branches would silently go missing.
        return value.Length <= maxLength ? value : throw new UserException("Too many entries are selected for this report.");
    }
}