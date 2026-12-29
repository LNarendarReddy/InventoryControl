using System.Data;
using Dapper;
using NSRetail.Web.Api.Core;
using static NSRetail.Web.Api.Modules.Admin.AdminData;

namespace NSRetail.Web.Api.Modules.Admin;

/// <summary>Dealer List and Supplier of the Windows app, with the items of a supplier.</summary>
public class DealerService(Database database, LookupService lookups, EditableLists lists, CurrentUser user)
{
    private const int ItemsAtMost = 100;

    public async Task<ReportRun> ListAsync(string? status, CancellationToken cancel)
    {
        await using var connection = database.Connect();
        var states = (await connection.StatesAsync()).ToDictionary(state => state.Id, state => state.Name);
        string? only = status switch { "all" => null, "inactive" => "In-Active", _ => "Active" };
        return lists.Show("Dealers", await database.ReadProcedureAsync("USP_R_DEALER_METADATA", null, null, cancel),
        [
            new("DEALERNAME", "Name"), new("VENDORCODE", "Vendor Code"), new("ADDRESS", "Address"), new("STATENAME", "State") { Source = "STATEID", Names = states },
            new("PHONENO", "Mobile"), new("EMAILID", "Email"), new("GSTIN", "GSTIN"), new("PANNUMBER", "Pan Number"), new("AUTORUNFREQTXT", "Auto-Run Freq."),
            new("STATUS", "Status"), new("SHIPPINGADDRESS", "Shipping Address", true), .. ListColumn.Audit(),
            new("DEALERID", "DEALERID"), new("STATEID", "STATEID"), new("AUTORUNFREQID", "AUTORUNFREQID")
        ], ("STATUS", value => only is null || (string?)value == only));
    }

    public async Task<DealerFormLists> FormListsAsync()
    {
        await using var connection = database.Connect();
        return new DealerFormLists(await connection.StatesAsync(),
            await connection.EntriesAsync("SELECT ENUMID AS Id, CAST(ENUMVALUE AS varchar(200)) AS Name FROM dbo.ENUMLIST WHERE ISACTIVE = 1 AND ENUMTYPE = 'Weekly' ORDER BY ENUMID"));
    }

    /// <param name="id">0 for a new dealer.</param>
    public async Task<SavedEntry> SaveAsync(int id, DealerInput input)
    {
        string name = Text(input.Name, "Supplier Name", 100), address = Text(input.Address, "Billing Address", 500),
            shipping = Text(input.ShippingAddress, "Shipping Address", 4000), phone = Text(input.Phone, "Phone Number", 20), email = Text(input.Email, "Email", 50),
            gstin = Text(input.Gstin, "GSTIN", 20), pan = Text(input.PanNumber, "Pan Number", 20), vendorCode = Text(input.VendorCode, "Vendor Code", 20);
        int state = Picked(input.StateId, "State");
        await using var connection = database.Connect();
        if (id > 0) await connection.CheckExistsAsync("TBLDEALER", "DEALERID", id, "dealer", "1 = 1");
        await connection.CheckExistsAsync("TBLSTATE", "STATEID", state, "state", "1 = 1");
        if (input.AutoRunFreqId is int day) await connection.CheckExistsAsync("ENUMLIST", "ENUMID", day, "auto-run day", "ENUMTYPE = 'Weekly'");
        int saved = await connection.SaveAsync("USP_CU_DEALER", new
        {
            DEALERID = id, DEALERNAME = name, ADDRESS = address, SHIPPINGADDRESS = shipping, STATEID = state, PHONENO = phone, GSTIN = gstin, PANNUMBER = pan,
            VENDORCODE = vendorCode, AUTORUNFREQID = input.AutoRunFreqId, EMAILID = email, USERID = user.UserId
        }, "dealer name");
        lookups.Clear();
        return new SavedEntry(saved);
    }

    public async Task DeleteAsync(int id)
    {
        await using var connection = database.Connect();
        await connection.CheckExistsAsync("TBLDEALER", "DEALERID", id, "dealer");
        await connection.SaveAsync("USP_D_DEALER", new { DEALERID = id, USERID = user.UserId }, "dealer");
        lookups.Clear();
    }

    public async Task UndeleteAsync(int id)
    {
        await using var connection = database.Connect();
        await connection.CheckExistsAsync("TBLDEALER", "DEALERID", id, "in-active dealer", "DELETEDDATE IS NOT NULL");
        await connection.ExecuteAsync("USP_UD_DEALER", new { DEALERID = id, USERID = user.UserId }, commandType: CommandType.StoredProcedure);
        lookups.Clear();
    }

    public async Task<List<DealerItem>> ItemsAsync(int id)
    {
        await using var connection = database.Connect();
        return (await connection.QueryAsync("USP_R_SUPPLIER_ITEMS", new { SUPPLIERID = id }, commandType: CommandType.StoredProcedure)).Select(row => new DealerItem
        {
            MapId = (int)row.ITEMSUPPLIERMAPID, ItemId = (int)row.ITEMID, SkuCode = (string?)row.SKUCODE, ItemName = (string?)row.ITEMNAME, CategoryName = (string?)row.CATEGORYNAME,
            SubCategoryName = (string?)row.SUBCATEGORYNAME, BrandName = (string?)row.BRANDNAME, ManufacturerName = (string?)row.MANUFACTURERNAME
        }).ToList();
    }

    /// <summary>
    /// Items that are not mapped yet, as USP_R_ITEMSFORSUPPLIERSKUMAPPING, but only those that match. The Windows app loads all of them first.
    /// </summary>
    public async Task<List<DealerItem>> FindItemsAsync(int id, string? search)
    {
        if (search?.Trim() is not { Length: >= 2 } text) return [];
        string pattern = "%" + text.Replace("[", "[[]").Replace("%", "[%]").Replace("_", "[_]") + "%";
        await using var connection = database.Connect();
        return (await connection.QueryAsync<DealerItem>($"""
            SELECT TOP ({ItemsAtMost}) I.ITEMID AS ItemId, I.SKUCODE AS SkuCode, I.ITEMNAME AS ItemName, C.CATEGORYNAME AS CategoryName,
                S.SUBCATEGORYNAME AS SubCategoryName, B.BRANDNAME AS BrandName, M.MANUFACTURERNAME AS ManufacturerName
            FROM dbo.ITEM I
            INNER JOIN dbo.TBLCATEGORY C ON C.CATEGORYID = I.CATEGORYID
            LEFT JOIN dbo.SUBCATEGORY S ON S.SUBCATEGORYID = I.SUBCATEGORYID
            LEFT JOIN dbo.TBLBRAND B ON B.BRANDID = I.BRANDID
            LEFT JOIN dbo.TBLMANUFACTURER M ON M.MANUFACTURERID = I.MANUFACTURERID
            WHERE I.DELETEDDATE IS NULL AND (I.ITEMNAME LIKE @pattern OR I.SKUCODE LIKE @pattern)
              AND NOT EXISTS (SELECT 1 FROM dbo.ITEMSUPPLIERMAP X WHERE X.ITEMID = I.ITEMID AND X.SUPPLIERID = @id AND X.DELETEDDATE IS NULL)
            ORDER BY I.ITEMNAME
            """, new { id, pattern })).ToList();
    }

    public async Task<SavedEntry> AddItemAsync(int id, int itemId)
    {
        await using var connection = database.Connect();
        await connection.CheckExistsAsync("TBLDEALER", "DEALERID", id, "dealer", "1 = 1");
        await connection.CheckExistsAsync("ITEM", "ITEMID", itemId, "item");
        if (await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.ITEMSUPPLIERMAP WHERE SUPPLIERID = @id AND ITEMID = @itemId AND DELETEDDATE IS NULL", new { id, itemId }) > 0)
            throw new UserException("Item already mapped.");
        return new SavedEntry(await connection.SaveAsync("USP_CU_SUPPLIERSKUMAP", new { SUPPLIERID = id, ITEMID = itemId, USERID = user.UserId }, "item"));
    }

    public async Task RemoveItemAsync(int id, int mapId)
    {
        await using var connection = database.Connect();
        if (await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.ITEMSUPPLIERMAP WHERE ITEMSUPPLIERMAPID = @mapId AND SUPPLIERID = @id AND DELETEDDATE IS NULL", new { id, mapId }) == 0)
            throw new UserException("This item is not mapped to the supplier.", 404);
        await connection.ExecuteAsync("USP_D_SUPPLIERITEM", new { ITEMSUPPLIERMAPID = mapId, USERID = user.UserId }, commandType: CommandType.StoredProcedure);
    }
}
