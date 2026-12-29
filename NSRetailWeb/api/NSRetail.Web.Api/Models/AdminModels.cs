namespace NSRetail.Web.Api.Models;

/// <summary>What the signed-in user may do in Admin. The screens are listed by the id of their menu entry.</summary>
public record AdminRights(Dictionary<string, ScreenRights> Screens, bool ClearHddNumber);
public record ScreenRights(bool Create, bool Update, bool Delete);

public record Entry(int Id, string Name);
public record SavedEntry(int Id);

public record BranchFormLists(List<Entry> States, List<Entry> Supervisors, List<Entry> Grades);
public record BranchInput(string? Code, string? Name, string? Address, int? StateId, string? Phone, string? Landline, string? Email,
    int? SupervisorId, bool IsWarehouse, bool EnableDraftBills, int? GradeId, string? Zone);

public record Gateway(int Id, string Name, string Type);
/// <summary>The two settings of a gateway. A stored password is never sent, only that there is one.</summary>
public record GatewaySettings(string? First, string? Second, bool HasPassword);
public record CounterForm(List<Entry> Branches, List<Gateway> Gateways, int? GatewayId, GatewaySettings? Settings);
public record CounterInput(string? Name, int? BranchId, bool IsMobile, int? GatewayId, string? First, string? Second);
public record CounterModes(List<Entry> Branches, List<Gateway> Gateways, List<CounterMode> Modes);
public record CounterMode(int Id, string Name, bool Configurable, bool Available, int? GatewayId, GatewaySettings Settings);
/// <param name="Modes">Only the payment modes that are available on the counter.</param>
public record CounterModesInput(string? Name, int? BranchId, bool IsMobile, List<CounterModeInput>? Modes);
public record CounterModeInput(int Id, int? GatewayId, string? First, string? Second);
public record ClearHddInput(string? Reason);

public record DealerFormLists(List<Entry> States, List<Entry> AutoRunDays);
public record DealerInput(string? Name, string? Address, string? ShippingAddress, int? StateId, string? Phone, string? Email, string? Gstin,
    string? PanNumber, string? VendorCode, int? AutoRunFreqId);
public class DealerItem
{
    public int? MapId { get; init; }
    public int ItemId { get; init; }
    public string? SkuCode { get; init; }
    public string? ItemName { get; init; }
    public string? CategoryName { get; init; }
    public string? SubCategoryName { get; init; }
    public string? BrandName { get; init; }
    public string? ManufacturerName { get; init; }
}
public record DealerItemInput(int ItemId);

public record PaymentModeInput(string? Name, bool GatewayConfigurable);
public record UnitInput(string? DisplayValue, int? BaseUnitId, decimal? Multiplier);
public record TaxInput(string? Code, decimal? Cgst, decimal? Sgst, decimal? Igst, decimal? Cess);
public record PrinterInput(int? TypeId, string? Name);

public record PosReleases(string? AppVersion, string? DbVersion, ReportRun Counters);
public record PosReleaseInput(int[]? CounterIds);
public record ReleasedCounters(int Count);
public record TaskOutput(string Text);
