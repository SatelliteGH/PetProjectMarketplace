using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Products;

namespace PetProject.API.Infrastructure.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
      public void Configure(EntityTypeBuilder<Product> entity)
      {
            entity.Property(product => product.Name)
                  .HasMaxLength(200)
                  .IsRequired();

            entity.Property(product => product.Description)
                  .HasMaxLength(4000)
                  .IsRequired();

            entity.Property(product => product.Price)
                  .HasPrecision(18, 2);

            entity.Property(product => product.IsDeleted)
                  .HasDefaultValue(false);

            entity.Property(product => product.CategoryId)
                  .ValueGeneratedNever();

            entity.Property(product => product.SellerProfileId)
                  .ValueGeneratedNever();

            entity.HasIndex(product => new { product.IsPublished, product.PublishedAt, product.Id });
            entity.HasIndex(product => new { product.IsPublished, product.Price, product.Id });
            entity.HasIndex(product => new { product.IsPublished, product.Name, product.Id });


            entity.ToTable(table =>
            {
                  table.HasCheckConstraint("CK_Products_Price_NonNegative", "\"Price\" >= 0");
                  table.HasCheckConstraint("CK_Products_Stock_NonNegative", "\"Stock\" >= 0");
            });

            entity.HasOne(product => product.SellerProfile)
                  .WithMany(profile => profile.Products)
                  .HasForeignKey(product => product.SellerProfileId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(product => product.Category)
                  .WithMany(category => category.Products)
                  .HasForeignKey(product => product.CategoryId)
                  .OnDelete(DeleteBehavior.Restrict);
      }
}