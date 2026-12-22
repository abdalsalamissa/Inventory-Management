using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InventoryManagement.Application.Security;
using InventoryManagement.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace InventoryManagement.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var roleManager = provider.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var context = provider.GetRequiredService<ApplicationDbContext>();
        var configuration = provider.GetRequiredService<IConfiguration>();

        var logger = provider.GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(IdentitySeeder));

        foreach (var roleName in Roles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                var result = await roleManager.CreateAsync(new ApplicationRole { Name = roleName });
                if (!result.Succeeded)
                {
                    throw new InvalidOperationException(
                        $"Failed to create role '{roleName}': {FormatErrors(result.Errors)}");
                }

                logger.LogInformation("Seeded role: {RoleName}", roleName);
            }
        }

        bool seededAny = false;

        foreach (var (roleName, defaultPermissions) in DefaultRolePermissions.Mapping)
        {
            var role = await context.Roles.FirstOrDefaultAsync(r => r.Name == roleName, ct);
            
            if (role == null || role.HasDefaultPermissionsSeeded)
            {
                continue;
            }

            // Optimization: Load existing permissions once per role instead of querying per permission
            var existingPermissions = await context.RolePermissions
                .Where(rp => rp.RoleId == role.Id)
                .Select(rp => rp.Permission)
                .ToHashSetAsync(ct);

            bool roleUpdated = false;

            foreach (var permission in defaultPermissions)
            {
                if (!existingPermissions.Contains(permission))
                {
                    context.RolePermissions.Add(new RolePermission
                    {
                        RoleId = role.Id,
                        Permission = permission
                    });
                    existingPermissions.Add(permission);
                    roleUpdated = true;
                }
            }

            if (roleUpdated)
            {
                role.HasDefaultPermissionsSeeded = true;
                seededAny = true;
            }
        }

        if (seededAny)
        {
            await context.SaveChangesAsync(ct);
            logger.LogInformation("Seeded default role permissions.");
        }

        if ((await userManager.GetUsersInRoleAsync(Roles.Owner)).Any())
        {
            logger.LogInformation("An Owner already exists; skipping Owner seed.");
            return;
        }

        var email = configuration["Seed:OwnerEmail"];
        var password = configuration["Seed:OwnerPassword"];
        var fullName = configuration["Seed:OwnerFullName"];

        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password) ||
            string.IsNullOrWhiteSpace(fullName))
        {
            logger.LogWarning(
                "Owner seed skipped: one or more of Seed:OwnerEmail, Seed:OwnerPassword, Seed:OwnerFullName is missing.");
            return;
        }

        var owner = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName
        };

        var createResult = await userManager.CreateAsync(owner, password);
        if (!createResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to create Owner user '{email}': {FormatErrors(createResult.Errors)}");
        }

        var addToRoleResult = await userManager.AddToRoleAsync(owner, Roles.Owner);
        if (!addToRoleResult.Succeeded)
        {
            throw new InvalidOperationException(
                $"Failed to assign Owner role to '{email}': {FormatErrors(addToRoleResult.Errors)}");
        }

        logger.LogInformation("Seeded Owner user: {Email}", email);
    }

    private static string FormatErrors(IEnumerable<IdentityError> errors) =>
        string.Join("; ", errors.Select(e => $"{e.Code}: {e.Description}"));
}