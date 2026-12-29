namespace NSRetail.Web.Api.Modules.Admin;

/// <summary>The access keys of the Admin screens, as in the Windows app. A screen key is followed by one of the actions of <see cref="Can"/>.</summary>
public static class AdminKeys
{
    public const string
        Branch = "AC3A8088-8296-4494-B11F-29D031071E2D",
        Counter = "D7371CA4-24FF-44FB-911B-7801FC5180F3",
        PosRelease = "A7F3C9D2-8B41-4E6A-9D57-2C1F8E3B6A90",
        Dealer = "0DF3A103-9ECD-465D-9968-DCBF9A23C626",
        PaymentMode = "5A872299-57E3-4DB3-A55A-8BFE9CFB346B",
        Unit = "A416FBC9-2AFB-4EC6-A27D-A8E07C617443",
        Tax = "A37FD97E-C922-4FD9-8870-BB993E5EBF93",
        SyncStatus = "9CAA2F56-0259-494A-8CA1-B365E79A6A5E";
    public const string
        ClearHddNumber = "6E68CDA9-E0A0-4084-89DD-99BE86F4BEF1::Execute",
        Printers = "E5749E5C-0AA3-4862-A312-F1F53C5566E8::Execute",
        ClearTestSales = "C7AA2C44-DC0A-43CF-85EB-1EDAB5E09674::Execute",
        ClearProcedureCache = "FD301834-8670-4C0C-86BD-17930E950E3B::Execute";
}

public static class Can
{
    public const string View = "::View", Create = "::Create", Update = "::Update", Delete = "::Delete";
}
