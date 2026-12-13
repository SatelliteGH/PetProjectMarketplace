using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Users;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Infrastructure.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
      public void Configure(EntityTypeBuilder<User> entity)
      {
            entity.HasKey(user => user.Id);

            entity.HasIndex(user => user.Email)
                  .IsUnique()
                  .HasDatabaseName(ConstraintNames.User.Email);

            entity.Property(user => user.Email)
                  .HasMaxLength(254)
                  .IsRequired();

            entity.Property(user => user.DisplayName)
                  .HasMaxLength(50)
                  .IsRequired();

            entity.Property(user => user.PasswordHash)
                  .HasMaxLength(512)
                  .IsRequired();

            entity.HasOne(user => user.Role)
                  .WithMany(role => role.Users)
                  .HasForeignKey(user => user.RoleId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(user => user.SellerProfile)
                  .WithOne(profile => profile.User)
                  .HasForeignKey<SellerProfile>(profile => profile.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
      }
}