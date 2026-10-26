using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Users;

namespace PetProject.API.Infrastructure.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
      public void Configure(EntityTypeBuilder<User> entity)
      {
            entity.HasKey(user => user.Id);

            entity.HasIndex(user => user.Email)
                  .IsUnique();

            entity.Property(user => user.Email)
                  .HasMaxLength(254)
                  .IsRequired();

            entity.Property(user => user.PasswordHash)
                  .HasMaxLength(512)
                  .IsRequired();

            entity.Property(user => user.Type)
                  .IsRequired();
      }
}
