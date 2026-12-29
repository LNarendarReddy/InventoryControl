using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace NSRetail.Web.Api.Models;

/// <summary>The dates and the branch selected at the top of the dashboard. Without a branch the figures cover the whole company.</summary>
public class DashboardFilter
{
    [BindRequired] public DateOnly From { get; init; }
    [BindRequired] public DateOnly To { get; init; }
    public int? Branch { get; init; }
}

public record DashboardStatus(DateTime? FirstDate, DateTime? DataTill, DateTime? CompletedDate);

public class DashboardDay
{
    public DateTime SummaryDate { get; init; }
    public bool Previous { get; init; }
    public decimal PurchaseAvgCost { get; init; }
    public decimal PurchaseLatestCost { get; init; }
    /// <summary>Stock entry made at the branches, without that of the warehouse.</summary>
    public decimal BranchPurchaseAvgCost { get; set; }
    public decimal BranchPurchaseLatestCost { get; set; }
    public decimal DispatchAvgCost { get; init; }
    public decimal DispatchLatestCost { get; init; }
    public decimal SaleAvgCost { get; init; }
    public decimal SaleLatestCost { get; init; }
    public decimal SaleValue { get; init; }
    public int BillCount { get; init; }
}

public class DashboardBranch
{
    public int BranchId { get; init; }
    public string BranchName { get; init; } = "";
    public decimal InwardAvgCost { get; init; }
    public decimal InwardLatestCost { get; init; }
    public decimal SaleAvgCost { get; init; }
    public decimal SaleLatestCost { get; init; }
    public decimal SaleValue { get; init; }
    public decimal PreviousSaleValue { get; init; }
    public int BillCount { get; init; }
    public int PendingBillCount { get; init; }
    public decimal PendingValue { get; init; }
    public DateTime? PendingSince { get; init; }
}

public class DashboardCategory
{
    public int CategoryId { get; init; }
    public string CategoryName { get; init; } = "";
    public decimal SaleValue { get; init; }
    public decimal PreviousSaleValue { get; init; }
}

public class DashboardItem
{
    public int ItemId { get; init; }
    public string? SkuCode { get; init; }
    public string? ItemName { get; init; }
    public string? CategoryName { get; init; }
    public decimal SaleQuantity { get; init; }
    public decimal SaleValue { get; init; }
    /// <summary>Sales of all items, also of those not in the list.</summary>
    [JsonIgnore] public decimal TotalSaleValue { get; init; }
}

/// <summary>A brand, manufacturer, classification or sub classification.</summary>
public class DashboardGroup
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string? ParentName { get; init; }
    public decimal SaleValue { get; init; }
    public decimal PreviousSaleValue { get; init; }
}

public class TodayBranch
{
    public int BranchId { get; init; }
    public string BranchName { get; init; } = "";
    public int BillCount { get; init; }
    /// <summary>Bill amount with tax.</summary>
    public decimal SaleValue { get; init; }
    public decimal TaxValue { get; init; }
    public DateTime LastBill { get; init; }
}

public class TodayRefund
{
    public int BranchId { get; init; }
    public int RefundCount { get; init; }
    public decimal RefundValue { get; init; }
}

public class TodayPayment
{
    public int BranchId { get; init; }
    public string MopName { get; init; } = "";
    public decimal MopValue { get; init; }
}

public class DashboardSummary
{
    public List<DashboardDay> Days { get; init; } = [];
    public List<DashboardBranch> Branches { get; init; } = [];
    public List<DashboardCategory> Categories { get; init; } = [];
}

public class DashboardItemList
{
    /// <summary>Sales of all items.</summary>
    public decimal Total { get; init; }
    public List<DashboardItem> Items { get; init; } = [];
}

public class DashboardGroups
{
    public List<DashboardGroup> Brands { get; init; } = [];
    public List<DashboardGroup> Manufacturers { get; init; } = [];
    public List<DashboardGroup> Classifications { get; init; } = [];
    public List<DashboardGroup> SubClassifications { get; init; } = [];
}

public class TodaySales
{
    public List<TodayBranch> Branches { get; init; } = [];
    public List<TodayPayment> Payments { get; init; } = [];
    public List<TodayRefund> Refunds { get; init; } = [];
    public DateTime ReadAt { get; init; }
}
