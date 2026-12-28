using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports.Definitions;

/// <summary>What the transaction reports share: dates, active branches, categories of the user and the usual parameters.</summary>
public abstract class TransactionReport : Report
{
    private const int AllCategories = 13; // Users of this category see every category.
    protected static readonly int[] Warehouses = [45, 100];
    private static readonly int[] NotStores = [45, 91, 92, 97, 100, 103];

    protected static readonly Filter Periodicity = new("periodicity", "Periodicity", FilterKind.Period)
        { Periods = ["Hourly", "Daily", "Monthly", "Yearly"], AdjustsDates = true };
    protected static readonly Filter From = new("fromDate", "From Date", FilterKind.Date) { DefaultDays = -7 };
    protected static readonly Filter To = new("toDate", "To Date", FilterKind.Date);
    protected static readonly Filter Category = new("categories", "Category", FilterKind.Categories);
    protected static readonly Filter Item = new("item", "Item Code", FilterKind.Item, Required: false);

    protected static readonly IncludeOption Date = new("IncludeDate", "Date", ["PERIODOCITY"], true);
    protected static readonly IncludeOption CategoryName = new("IncludeCategory", "Category", ["CATEGORYNAME"]);
    protected static readonly IncludeOption SubCategoryName = new("IncludeSubCategory", "SubCategory", ["SUBCATEGORYNAME"]);
    protected static readonly IncludeOption Brand = new("IncludeBrand", "Brand", ["BRANDNAME"]);
    protected static readonly IncludeOption Manufacturer = new("IncludeManufacturer", "Manufacturer", ["MANUFACTURERNAME"]);
    protected static readonly IncludeOption TrayNumber = new("IncludeTrayNumber", "Tray Number", ["TRAYNUMBER"]);

    /// <summary>
    /// False: active branches and the categories of the user, all ticked, as in ControlBoundCompleted of the Windows app.
    /// True: the lists of SearchCriteriaBase, with closed branches, and the usual branches and category not ticked.
    /// </summary>
    protected virtual bool CommonLists => false;

    public override Task<List<Branch>> BranchesAsync(ReportContext context) =>
        context.Lookups.BranchesAsync(context.User.Database, includeDeleted: CommonLists);
    public override bool IsBranchTicked(Branch branch) => !CommonLists || base.IsBranchTicked(branch);
    public override bool IsCategoryTicked(Category category) => !CommonLists || base.IsCategoryTicked(category);
    public override async Task<List<Category>> CategoriesAsync(ReportContext context)
    {
        var all = await base.CategoriesAsync(context);
        return CommonLists || context.User.CategoryId == AllCategories ? all : all.Where(category => category.Id == context.User.CategoryId).ToList();
    }

    protected static bool IsStore(Branch branch) => !branch.IsWarehouse && !NotStores.Contains(branch.Id);

    protected static async Task<List<FilterOption>> WarehouseOptionsAsync(ReportContext context) =>
        (await context.Lookups.BranchesAsync(context.User.Database, includeDeleted: false))
            .Where(branch => Warehouses.Contains(branch.Id)).Select(branch => new FilterOption(branch.Id, branch.Name, Ticked: true)).ToList();

    /// <summary>Parameters of every transaction report with F3 options. Lists are varchar(max) in these procedures.</summary>
    protected Dictionary<string, object?> Parameters(ReportInput input)
    {
        var parameters = IncludeParameters(input);
        parameters["FromDate"] = input.From;
        parameters["ToDate"] = input.To;
        parameters["BranchID"] = Join(input.Branches);
        if (Filters.Contains(Periodicity)) parameters["Periodicity"] = input.Periodicity;
        if (Filters.Contains(Category)) parameters["CategoryID"] = Join(input.Categories);
        parameters["ITEMID"] = input.ItemId ?? 0;
        return parameters;
    }

    protected static Task<ResultTable> ReadAsync(string procedure, Dictionary<string, object?> parameters, ReportContext context) =>
        context.Database.ReadProcedureAsync(procedure, parameters, context.User.Database, context.Cancel);
}