using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Users;

namespace PetProject.API.Infrastructure.Persistence.Configurations;

public sealed class PermissionConfiguration : IEntityTypeConfiguration<Permission>
{
    public void Configure(EntityTypeBuilder<Permission> builder)
    {
        builder.HasKey(permission => permission.Id);

        builder.Property(permission => permission.Code)
               .HasMaxLength(150)
               .IsRequired();

        builder.HasIndex(permission => permission.Code)
               .IsUnique()
               .HasDatabaseName(ConstraintNames.Permission.Code);

        builder.Property(permission => permission.Description)
               .HasMaxLength(500)
               .IsRequired();
    }
}