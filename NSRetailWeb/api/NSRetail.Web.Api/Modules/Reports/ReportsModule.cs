using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports;

public record ExportRequest(string[] Columns, int[]? Rows);

public class ReportsModule : IWebModule
{
    public string RoutePrefix => "/reports";

    public void AddServices(IServiceCollection services)
    {
        services.AddSingleton<ReportMenu>();
        services.AddSingleton<ReportResults>();
        foreach (var type in typeof(Report).Assembly.GetTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(typeof(Report))))
            services.AddSingleton(typeof(Report), type);
    }

    public void MapEndpoints(RouteGroupBuilder group)
    {
        group.RequireModule("reports", "reports");

        group.MapGet("/menu", async (ReportMenu menu, IEnumerable<Report> reports, AccessService access, CurrentUser user) =>
            menu.For((await access.GetAsync(user.UserId))!, reports.Select(report => report.Id).ToHashSet()));

        group.MapGet("/items", async (string? search, LookupService lookups, CurrentUser user) =>
        {
            string text = search?.Trim() ?? "";
            if (text.Length < 2) return [];
            return (await lookups.ItemCodesAsync(user.Database)).Where(item => item.Code.StartsWith(text, StringComparison.OrdinalIgnoreCase)
                || item.SkuCode.StartsWith(text, StringComparison.OrdinalIgnoreCase)
                || item.Name.Contains(text, StringComparison.OrdinalIgnoreCase)).Take(50).ToList();
        });

        group.MapGet("/{id}", async (string id, HttpContext http) =>
        {
            var (report, context) = await OpenAsync(id, http);
            var branches = report.Filters.Any(filter => filter.Kind == FilterKind.Branches) ? await report.BranchesAsync(context) : [];
            var categories = report.Filters.Any(filter => filter.Kind == FilterKind.Categories) ? await report.CategoriesAsync(context) : [];
            var options = new Dictionary<string, List<FilterOption>>();
            foreach (var filter in report.Filters.Where(filter => filter.Kind is FilterKind.Choice or FilterKind.Choices))
                options[filter.Id] = await report.OptionsAsync(filter.Id, context);
            return new
            {
                report.Id, report.Title, report.Note,
                mode = report.Mode?.Name,
                filters = report.Filters.Select(filter => new
                {
                    filter.Id, filter.Label, kind = filter.Kind.ToString().ToLowerInvariant(),
                    filter.Required, filter.DefaultDays, filter.Periods, filter.AdjustsDates, options = options.GetValueOrDefault(filter.Id) ?? []
                }),
                includes = report.Includes.Select(option => new { option.Id, option.Title, option.Default }),
                branches = branches.Select(branch => new { branch.Id, branch.Name, ticked = report.IsBranchTicked(branch) }),
                categories = categories.Select(category => new { category.Id, category.Name, ticked = report.IsCategoryTicked(category) })
            };
        });

        group.MapPost("/{id}/run", async (string id, ReportInput input, HttpContext http, ReportResults results) =>
        {
            var (report, context) = await OpenAsync(id, http);
            var table = await report.RunAsync(input, context);
            var columns = ReportColumns.Describe(report, input, table);
            string? periodicity = input.Running ? "Daily" : input.Periodicity;
            return new { resultId = results.Add(context.User.UserId, report.Title, columns, table, periodicity), periodicity, columns, rows = table.Rows };
        });

        group.MapPost("/results/{resultId}/excel", (string resultId, ExportRequest request, CurrentUser user, ReportResults results) =>
        {
            var result = results.Find(resultId, user.UserId)
                ?? throw new UserException("These results are no longer held on the server. Search again, then export.", 410);
            return Results.File(ReportExcel.Create(result, request.Columns, request.Rows),
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{result.Title}.xlsx");
        });
    }

    private static async Task<(Report, ReportContext)> OpenAsync(string id, HttpContext http)
    {
        var services = http.RequestServices;
        var user = services.GetRequiredService<CurrentUser>();
        var access = (await services.GetRequiredService<AccessService>().GetAsync(user.UserId))!;
        var report = services.GetServices<Report>().FirstOrDefault(report => report.Id == id);
        if (report is null || !services.GetRequiredService<ReportMenu>().CanOpen(id, access))
            throw new UserException("This report is not available to you.", 404);
        return (report, new ReportContext(services.GetRequiredService<Database>(), services.GetRequiredService<LookupService>(), user, access, http.RequestAborted));
    }
}