
namespace InventoryManagement.Application.Security;

public static class Roles
{
    public const string Owner = "Owner";
    public const string Employee = "Employee";
    public const string SalesRepresentative = "SalesRepresentative";

    public static readonly string[] All = [Owner, Employee, SalesRepresentative];
}
