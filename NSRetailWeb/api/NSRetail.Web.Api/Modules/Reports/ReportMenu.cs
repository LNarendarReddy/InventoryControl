using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports;

/// <summary>The report menu of the Windows app (frmMain.cs), in the same order and with the same access keys.</summary>
public class ReportMenu() : MenuTree(Read<List<MenuNode>>("NSRetail.Web.Api.Modules.Reports.ReportMenu.json"));
