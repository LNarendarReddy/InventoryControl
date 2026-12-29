namespace NSRetail.Web.Api.Core;

/// <summary>The left menus of all modules except Reports: the ribbon of the Windows app (frmMain), in the same order and with the same access keys.</summary>
public class ModuleMenus
{
    /// <summary>Screens that are on the web. A new screen is added here and in the module's page on the web.</summary>
    private static readonly HashSet<string> Available = 
    [
        "users", "roles",
        "branch.branches", "branch.counters", "branch.pos-releases", "supplier.dealers", "other.modes-of-payment", "other.units", "other.tax", "other.printers",
        "sync.sync-status", "sync.clear-test-sales", "database.clear-procedure-cache"
    ];

    private readonly Dictionary<string, MenuTree> menus = MenuTree.Read<Dictionary<string, List<MenuNode>>>("NSRetail.Web.Api.Core.ModuleMenus.json")
        .ToDictionary(entry => entry.Key, entry => new MenuTree(entry.Value));

    public List<MenuItem> For(string moduleId, HashSet<string> access)
    {
        if (!menus.TryGetValue(moduleId, out var menu)) throw new UserException("This module does not exist.", 404);
        if (!ModuleAccess.CanOpen(moduleId, access)) throw new UserException("You do not have access to this module.", 403);
        return menu.For(access, Available);
    }
}
