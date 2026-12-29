using Dapper;
using NSRetail.Web.Api.Core;
using static NSRetail.Web.Api.Modules.Admin.AdminData;

namespace NSRetail.Web.Api.Modules.Admin;

/// <summary>The small lists of the Windows app: Mode Of Payment, Units Of Measurement, Tax and Printer Master.</summary>
public class MasterService(Database database, EditableLists lists, CurrentUser user)
{
    public async Task<ReportRun> PaymentModesAsync(CancellationToken cancel) => lists.Show("Modes Of Payment", await database.ReadProcedureAsync("USP_R_MOP", null, null, cancel),
        [new("MOPNAME", "MOP"), new("ISGATEWAYCONFIGURABLE", "Gateway Configurable"), .. ListColumn.Audit(), new("MOPID", "MOPID")]);

    public async Task<SavedEntry> SavePaymentModeAsync(int id, PaymentModeInput input)
    {
        string name = Text(input.Name, "MOP", 50);
        await using var connection = database.Connect();
        await connection.CheckUniqueAsync("TBLMOP", "MOPID", "MOPNAME", id, name, "mode of payment");
        return new SavedEntry(await connection.SaveAsync("USP_CU_MOP",
            new { MOPID = id, MOPNAME = name, USERID = user.UserId, ISGATEWAYCONFIGURABLE = input.GatewayConfigurable }, "mode of payment"));
    }

    public Task DeletePaymentModeAsync(int id) => DeleteAsync("USP_D_MOP", "TBLMOP", "MOPID", id, new { MOPID = id, USERID = user.UserId }, "mode of payment");

    public async Task<ReportRun> UnitsAsync(CancellationToken cancel) => lists.Show("Units Of Measurement", await database.ReadProcedureAsync("USP_R_UOM", null, null, cancel),
        [new("DISPLAYVALUE", "Display Value"), new("MULTIPLIER", "Multiplier"), new("BASEUOM", "Base UOM"), .. ListColumn.Audit(), new("UOMID", "UOMID"), new("BASEUOMID", "BASEUOMID")]);

    public async Task<List<Entry>> UnitEntriesAsync()
    {
        await using var connection = database.Connect();
        return await connection.EntriesAsync("SELECT UOMID AS Id, DISPLAYVALUE AS Name FROM dbo.UOM WHERE DELETEDDATE IS NULL ORDER BY LEN(DISPLAYVALUE), DISPLAYVALUE");
    }

    public async Task<SavedEntry> SaveUnitAsync(int id, UnitInput input)
    {
        string name = Text(input.DisplayValue, "Display Value", 20);
        int baseUnit = Picked(input.BaseUnitId, "Base UOM");
        decimal multiplier = Number(input.Multiplier, "Multiplier", 999.99m);
        await using var connection = database.Connect();
        if (id > 0) await connection.CheckExistsAsync("UOM", "UOMID", id, "unit");
        await connection.CheckExistsAsync("UOM", "UOMID", baseUnit, "base UOM", "1 = 1");
        await connection.CheckUniqueAsync("UOM", "UOMID", "DISPLAYVALUE", id, name, "unit");
        return new SavedEntry(await connection.SaveAsync("USP_CU_UOM",
            new { UOMID = id, DISPLAYVALUE = name, BASEUOMID = baseUnit, MULTIPLIER = multiplier, USERID = user.UserId }, "unit"));
    }

    public Task DeleteUnitAsync(int id) => DeleteAsync("USP_D_UOM", "UOM", "UOMID", id, new { UOMID = id, USERID = user.UserId }, "unit");

    public async Task<ReportRun> TaxesAsync(CancellationToken cancel) => lists.Show("Tax", await database.ReadProcedureAsync("USP_R_GST", null, null, cancel),
        [new("GSTCODE", "GST Code"), new("CGST", "CGST %"), new("SGST", "SGST %"), new("IGST", "IGST %"), new("CESS", "CESS %"), .. ListColumn.Audit("UPDATEDATE"), new("GSTID", "GSTID")]);

    public async Task<SavedEntry> SaveTaxAsync(int id, TaxInput input)
    {
        string code = Text(input.Code, "GST Code", 20);
        decimal cgst = Number(input.Cgst, "CGST %", 100), sgst = Number(input.Sgst, "SGST %", 100), igst = Number(input.Igst, "IGST %", 100), cess = Number(input.Cess, "CESS", 100);
        await using var connection = database.Connect();
        if (id > 0) await connection.CheckExistsAsync("GSTDETAIL", "GSTID", id, "GST code");
        await connection.CheckUniqueAsync("GSTDETAIL", "GSTID", "GSTCODE", id, code, "GST code");
        return new SavedEntry(await connection.SaveAsync("USP_CU_GST",
            new { GSTID = id, GSTCODE = code, CGST = cgst, SGST = sgst, IGST = igst, CESS = cess, USERID = user.UserId }, "GST code"));
    }

    public Task DeleteTaxAsync(int id) => DeleteAsync("USP_D_GST", "GSTDETAIL", "GSTID", id, new { GSTID = id, USERID = user.UserId }, "GST code");

    /// <summary>The printers of the signed-in user. The Windows app prints with them.</summary>
    public async Task<ReportRun> PrintersAsync(CancellationToken cancel) =>
        lists.Show("Printers", await database.ReadProcedureAsync("USP_R_PRINTERSETTINGS", new { USERID = user.UserId }, null, cancel),
            [new("PRINTERTYPENAME", "Printer Type"), new("PRINTERNAME", "Printer Name"), new("PRINTERSETTINGSID", "PRINTERSETTINGSID"), new("PRINTERTYPEID", "PRINTERTYPEID")]);

    public async Task<List<Entry>> PrinterTypesAsync()
    {
        await using var connection = database.Connect();
        return await connection.EntriesAsync("SELECT PRINTERTYPEID AS Id, CAST(PRINTERTYPENAME AS varchar(200)) AS Name FROM dbo.PRINTERTYPE ORDER BY PRINTERTYPEID");
    }

    public async Task<SavedEntry> SavePrinterAsync(int id, PrinterInput input)
    {
        int type = Picked(input.TypeId, "Printer Type");
        string name = Text(input.Name, "Printer Name", 500);
        await using var connection = database.Connect();
        await connection.CheckExistsAsync("PRINTERTYPE", "PRINTERTYPEID", type, "printer type", "1 = 1");
        // The procedure does not check whose printer it is.
        if (id > 0 && await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM dbo.PRINTERSETTINGS WHERE PRINTERSETTINGSID = @id AND USERID = @UserId", new { id, user.UserId }) == 0)
            throw new UserException("This printer does not exist.", 404);
        return new SavedEntry(await connection.SaveAsync("USP_CU_PRINTERSETTINGS",
            new { PRINTERSETTINGSID = id, PRINTERTYPEID = type, PRINTERNAME = name, USERID = user.UserId }, "printer"));
    }

    private async Task DeleteAsync(string procedure, string table, string idColumn, int id, object parameters, string noun)
    {
        await using var connection = database.Connect();
        await connection.CheckExistsAsync(table, idColumn, id, noun);
        await connection.SaveAsync(procedure, parameters, noun);
    }
}
