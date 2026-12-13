using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Users;

namespace PetProject.API.Infrastructure.Persistence.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.HasKey(role => role.Id);

        builder.Property(role => role.Name)
               .HasMaxLength(100)
               .IsRequired();

        builder.HasIndex(role => role.Name)
               .IsUnique()
               .HasDatabaseName(ConstraintNames.Role.Name);
    }
}