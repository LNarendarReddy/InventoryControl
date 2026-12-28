using System.Text.Json;
using NSRetail.Web.Api.Core;

namespace NSRetail.Web.Api.Modules.Reports;

public record MenuNode(string Id, string Title, string? AccessKey, List<MenuNode> Children);
public record MenuItem(string Id, string Title, bool Available, List<MenuItem> Children);

/// <summary>The report menu of the Windows app (frmMain.cs), in the same order and with the same access keys.</summary>
public class ReportMenu
{
    private readonly List<MenuNode> roots;

    public ReportMenu()
    {
        using var stream = typeof(ReportMenu).Assembly.GetManifestResourceStream("NSRetail.Web.Api.Modules.Reports.ReportMenu.json")!;
        roots = JsonSerializer.Deserialize<List<MenuNode>>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }

    public List<MenuItem> For(HashSet<string> access, ISet<string> available)
    {
        return Visible(roots);

        List<MenuItem> Visible(List<MenuNode> nodes) => nodes
            .Where(node => AccessService.Has(access, node.AccessKey))
            .Select(node => (node, children: Visible(node.Children)))
            .Where(entry => entry.node.Children.Count == 0 || entry.children.Count > 0)
            .Select(entry => new MenuItem(entry.node.Id, entry.node.Title, available.Contains(entry.node.Id), entry.children))
            .ToList();
    }

    /// <summary>A report needs access to itself and to every level above it.</summary>
    public bool CanOpen(string reportId, HashSet<string> access)
    {
        var nodes = roots;
        while (nodes.FirstOrDefault(node => reportId == node.Id || reportId.StartsWith(node.Id + ".")) is { } node)
        {
            if (!AccessService.Has(access, node.AccessKey)) return false;
            if (node.Id == reportId) return true;
            nodes = node.Children;
        }
        return false;
    }
}