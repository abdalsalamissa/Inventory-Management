using System.Collections.Generic;

namespace InventoryManagement.Application.Security;

public static class DefaultRolePermissions
{
    public static readonly IReadOnlyDictionary<string, IReadOnlyList<string>> Mapping = new Dictionary<string, IReadOnlyList<string>>
    {
        {
            Roles.Employee,
            [
                Permissions.Dashboard.View,
                Permissions.Products.View,
                Permissions.Products.Create,
                Permissions.Products.Edit,
                Permissions.Categories.View,
                Permissions.Categories.Create,
                Permissions.Categories.Edit,
                Permissions.Units.View,
                Permissions.Units.Create,
                Permissions.Units.Edit,
                Permissions.Suppliers.View,
                Permissions.Suppliers.Create,
                Permissions.Suppliers.Edit,
                Permissions.Customers.View,
                Permissions.Customers.Create,
                Permissions.Customers.Edit,
                Permissions.Representatives.View,
                Permissions.Representatives.Create,
                Permissions.Representatives.Edit,
                Permissions.Purchases.View,
                Permissions.Purchases.Create,
                Permissions.Sales.View,
                Permissions.Sales.Create,
                Permissions.Inventory.View,
                Permissions.Inventory.Adjust,
                Permissions.Expenses.View,
                Permissions.Expenses.Create,
                Permissions.Expenses.Edit,
                Permissions.Payments.View,
                Permissions.Payments.Create,
                Permissions.Reports.View
            ]
        },
        {
            Roles.SalesRepresentative,
            [
                Permissions.Products.View,
                Permissions.Customers.View,
                Permissions.Customers.Create,
                Permissions.Representatives.View,
                Permissions.Sales.View,
                Permissions.Sales.Create
            ]
        }
    };
}