using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InventoryManagement.Application.Security;
using InventoryManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryManagement.Infrastructure.Identity;

public class PermissionService : IPermissionService
{
    private readonly ApplicationDbContext _db;

    public PermissionService(ApplicationDbContext db) => _db = db;

    public async Task<IReadOnlySet<string>> GetPermissionsAsync(int userId, CancellationToken ct = default)
    {
        var isActive = await _db.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.IsActive)
            .FirstOrDefaultAsync(ct);

        if (!isActive)
            return new HashSet<string>();

        var roles = await _db.UserRoles
            .AsNoTracking()
            .Where(ur => ur.UserId == userId)
            .Join(_db.Roles.AsNoTracking(), ur => ur.RoleId, r => r.Id, (ur, r) => new { r.Id, r.Name })
            .ToListAsync(ct);

        if (roles.Any(r => r.Name == Roles.Owner))
            return new HashSet<string>(Permissions.All);

        var roleIds = roles.Select(r => r.Id).ToList();

        var permissions = await _db.RolePermissions
            .AsNoTracking()
            .Where(rp => roleIds.Contains(rp.RoleId))
            .Select(rp => rp.Permission)
            .Distinct()
            .ToListAsync(ct);

        return new HashSet<string>(permissions);
    }

    public async Task<bool> HasPermissionAsync(int userId, string permission, CancellationToken ct = default)
    {
        var permissions = await GetPermissionsAsync(userId, ct);
        return permissions.Contains(permission);
    }
}