using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Users;

namespace PetProject.API.Infrastructure.Persistence.Configurations;

public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.HasKey(rolePermission => new
        {
            rolePermission.RoleId,
            rolePermission.PermissionId
        });

        builder.HasOne(rolePermission => rolePermission.Role)
               .WithMany(role => role.RolePermissions)
               .HasForeignKey(rolePermission => rolePermission.RoleId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rolePermission => rolePermission.Permission)
               .WithMany(permission => permission.RolePermissions)
               .HasForeignKey(rolePermission => rolePermission.PermissionId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}