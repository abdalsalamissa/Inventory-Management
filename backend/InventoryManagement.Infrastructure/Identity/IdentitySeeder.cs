using InventoryManagement.Application.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace InventoryManagement.Infrastructure.Identity;

public static class IdentitySeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var roleManager = provider.GetRequiredService<RoleManager<ApplicationRole>>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = provider.GetRequiredService<IConfiguration>();

        // CHANGED (3): logger category is now "IdentitySeeder"
        var logger = provider.GetRequiredService<ILoggerFactory>()
            .CreateLogger(nameof(IdentitySeeder));

        // CHANGED (1): the three EnsureCreatedAsync lines are gone

        // 1. Seed every role (unchanged)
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

        // CHANGED (4): check for an Owner instead of "any user"
        if ((await userManager.GetUsersInRoleAsync(Roles.Owner)).Any())
        {
            logger.LogInformation("An Owner already exists; skipping Owner seed.");
            return;
        }

        // 2. Everything from here down is unchanged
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