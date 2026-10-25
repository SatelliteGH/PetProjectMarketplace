using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Users;

namespace PetProject.API.Infrastructure.Configurations;

public class SellerProfileConfiguration : IEntityTypeConfiguration<SellerProfile>
{
      public void Configure(EntityTypeBuilder<SellerProfile> entity)
      {
            entity.HasKey(profile => profile.UserId);

            entity.Property(profile => profile.StoreName)
                  .HasMaxLength(100)
                  .IsRequired();

            entity.HasOne(profile => profile.User)
                  .WithOne(user => user.SellerProfile)
                  .HasForeignKey<SellerProfile>(profile => profile.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
      }
}
