using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports;

/// <summary>Finds a report, checks that the user may open it, and runs it.</summary>
public class ReportService(IEnumerable<Report> reports, ReportMenu menu, ReportResults results, Database database,
    LookupService lookups, AccessService access, CurrentUser user)
{
    public async Task<List<MenuItem>> MenuAsync() =>
        menu.For((await access.GetAsync(user.UserId))!, reports.Select(report => report.Id).ToHashSet());

    public async Task<List<ItemCode>> FindItemsAsync(string? search)
    {
        string text = search?.Trim() ?? "";
        if (text.Length < 2) return [];
        return (await lookups.ItemCodesAsync(user.Database)).Where(item => item.Code.StartsWith(text, StringComparison.OrdinalIgnoreCase)
            || item.SkuCode.StartsWith(text, StringComparison.OrdinalIgnoreCase)
            || item.Name.Contains(text, StringComparison.OrdinalIgnoreCase)).Take(50).ToList();
    }

    public async Task<ReportDefinition> DefinitionAsync(string id, CancellationToken cancel)
    {
        var (report, context) = await OpenAsync(id, cancel);
        var branches = report.Filters.Any(filter => filter.Kind == FilterKind.Branches) ? await report.BranchesAsync(context) : [];
        var categories = report.Filters.Any(filter => filter.Kind == FilterKind.Categories) ? await report.CategoriesAsync(context) : [];
        var filters = new List<ReportFilter>();
        foreach (var filter in report.Filters)
            filters.Add(new ReportFilter(filter.Id, filter.Label, filter.Kind.ToString().ToLowerInvariant(), filter.Required, filter.DefaultDays,
                filter.Periods, filter.AdjustsDates,
                filter.Kind is FilterKind.Choice or FilterKind.Choices ? await report.OptionsAsync(filter.Id, context) : []));
        return new ReportDefinition(report.Id, report.Title, report.Note, report.Mode?.Name, filters,
            report.Includes.Select(option => new ReportInclude(option.Id, option.Title, option.Default)).ToList(),
            branches.Select(branch => new ReportChoice(branch.Id, branch.Name, report.IsBranchTicked(branch))).ToList(),
            categories.Select(category => new ReportChoice(category.Id, category.Name, report.IsCategoryTicked(category))).ToList());
    }

    public async Task<ReportRun> RunAsync(string id, ReportInput input, CancellationToken cancel)
    {
        var (report, context) = await OpenAsync(id, cancel);
        var table = await report.RunAsync(input, context);
        var columns = ReportColumns.Describe(report, input, table);
        string? periodicity = input.Running ? "Daily" : input.Periodicity;
        return new ReportRun(results.Add(user.UserId, report.Title, columns, table, periodicity), periodicity, columns, table.Rows);
    }

    public (Stream Content, string Name) Excel(string resultId, ExportRequest request)
    {
        var result = results.Find(resultId, user.UserId)
            ?? throw new UserException("These results are no longer held on the server. Search again, then export.", 410);
        return (ReportExcel.Create(result, request.Columns, request.Rows), $"{result.Title}.xlsx");
    }

    private async Task<(Report, ReportContext)> OpenAsync(string id, CancellationToken cancel)
    {
        var keys = (await access.GetAsync(user.UserId))!;
        var report = reports.FirstOrDefault(report => report.Id == id);
        if (report is null || !menu.CanOpen(id, keys)) throw new UserException("This report is not available to you.", 404);
        return (report, new ReportContext(database, lookups, user, keys, cancel));
    }
}
