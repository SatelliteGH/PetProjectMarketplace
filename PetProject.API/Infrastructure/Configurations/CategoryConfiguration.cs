using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Products;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Infrastructure.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
      public void Configure(EntityTypeBuilder<Category> entity)
      {
            entity.HasIndex(category => category.Name)
                  .IsUnique()
                  .HasDatabaseName(ConstraintNames.Category.Name);

            entity.Property(category => category.Name)
                  .HasMaxLength(100)
                  .IsRequired();
      }
}
