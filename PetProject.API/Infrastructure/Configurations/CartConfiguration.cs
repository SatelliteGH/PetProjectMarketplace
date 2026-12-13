using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Carts;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Infrastructure.Configurations;

public class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.ToTable("Carts");

        builder.HasKey(cart => cart.Id);

        builder.Property(cart => cart.Name)
               .HasMaxLength(100)
               .IsRequired();

        builder.Property(cart => cart.IsDefault)
               .HasDefaultValue(false);

        // Buyer can have many carts, but only one of them can be the default one.
        // "IsDefault" goes first so EF keeps the regular BuyerId index created for the foreign key.
        builder.HasIndex(cart => new { cart.IsDefault, cart.BuyerId })
               .IsUnique()
               .HasFilter("\"IsDefault\" = TRUE")
               .HasDatabaseName(ConstraintNames.Cart.Default);

        builder.HasOne(cart => cart.Buyer)
               .WithMany(user => user.Carts)
               .HasForeignKey(cart => cart.BuyerId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
