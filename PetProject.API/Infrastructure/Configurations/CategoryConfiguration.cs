using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Products;

namespace PetProject.API.Infrastructure.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
      public void Configure(EntityTypeBuilder<Category> entity)
      {
            entity.HasIndex(category => category.Name)
                  .IsUnique();

            entity.Property(category => category.Name)
                  .HasMaxLength(100)
                  .IsRequired();
      }
}
