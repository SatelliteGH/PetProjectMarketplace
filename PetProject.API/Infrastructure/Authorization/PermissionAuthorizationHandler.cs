using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Infrastructure.Authorization;

public sealed class PermissionAuthorizationHandler(AppDbContext dbContext) : AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context,
                                                         PermissionRequirement requirement)
    {
        string? userIdValue = context.User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(userIdValue, out int userId))
            return;

        bool hasPermission = await dbContext.Users
                                            .AsNoTracking()
                                            .Where(user => user.Id == userId)
                                            .SelectMany(user => user.Role.RolePermissions)
                                            .AnyAsync(rolePermission => rolePermission.Permission.Code == requirement.PermissionCode);

        if (hasPermission)
            context.Succeed(requirement);
    }
}