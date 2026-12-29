namespace NSRetail.Web.Api.Models;

public record Branch(int Id, string Name, bool IsWarehouse);
public record Category(int Id, string Name);
public record SubCategory(int Id, string Name, int CategoryId);
public record Supplier(int Id, string Name);
public record ItemCode(int ItemCodeId, int ItemId, string Code, string SkuCode, string Name);
