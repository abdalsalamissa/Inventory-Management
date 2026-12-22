using Microsoft.AspNetCore.Identity;

namespace InventoryManagement.Infrastructure.Identity;

public class ApplicationRole : IdentityRole<int>
{
    public string? Description {get; set; }
    public bool HasDefaultPermissionsSeeded { get; set; }
}
