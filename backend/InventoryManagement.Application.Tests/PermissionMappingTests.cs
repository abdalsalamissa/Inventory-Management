using System.Linq;
using Xunit;
using InventoryManagement.Application.Security;

namespace InventoryManagement.Application.Tests;

public class PermissionMappingTests
{
    [Fact]
    public void DefaultMapping_PermissionsExistInAll_AndHaveNoDuplicates()
    {
        // Arrange
        var allPermissions = Permissions.All;

        // Act & Assert
        foreach (var kvp in DefaultRolePermissions.Mapping)
        {
            var role = kvp.Key;
            var permissions = kvp.Value;

            // Assert no duplicates in the role's permission list
            Assert.Equal(permissions.Count, permissions.Distinct().Count());

            // Assert every permission exists in Permissions.All
            foreach (var permission in permissions)
            {
                Assert.Contains(permission, allPermissions);
            }
        }
    }

    [Fact]
    public void DefaultMapping_DoesNotContainOwner()
    {
        // Act & Assert
        Assert.False(DefaultRolePermissions.Mapping.ContainsKey(Roles.Owner),
            "Owner should not be a key in the default role permissions mapping as their permissions are implicit.");
    }

    [Fact]
    public void SalesRepresentative_DoesNotHaveInventoryView()
    {
        // Arrange
        var salesRepPermissions = DefaultRolePermissions.Mapping[Roles.SalesRepresentative];

        // Act & Assert
        Assert.DoesNotContain(Permissions.Inventory.View, salesRepPermissions);
    }
}
