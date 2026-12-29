using System.Text.Json;

namespace NSRetail.Web.Api.Core;

public record MenuNode(string Id, string Title, string? AccessKey, List<MenuNode>? Children)
{
    public List<MenuNode> Children { get; } = Children ?? [];
}

/// <summary>A left menu of the web app, with the access keys of the Windows app.</summary>
public class MenuTree(List<MenuNode> roots)
{
    /// <summary>The entries a user may see. A group without any visible entry is left out.</summary>
    /// <param name="available">Entries that are on the web already.</param>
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

    /// <summary>An entry needs access to itself and to every level above it.</summary>
    public bool CanOpen(string id, HashSet<string> access)
    {
        var nodes = roots;
        while (nodes.FirstOrDefault(node => id == node.Id || id.StartsWith(node.Id + ".")) is { } node)
        {
            if (!AccessService.Has(access, node.AccessKey)) return false;
            if (node.Id == id) return true;
            nodes = node.Children;
        }
        return false;
    }

    /// <param name="resource">A file built into the program, as set in the project file.</param>
    public static T Read<T>(string resource)
    {
        using var stream = typeof(MenuTree).Assembly.GetManifestResourceStream(resource)!;
        return JsonSerializer.Deserialize<T>(stream, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }
}
