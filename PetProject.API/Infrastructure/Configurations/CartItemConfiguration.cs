using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Carts;

namespace PetProject.API.Infrastructure.Configurations;

public class CartItemConfiguration : IEntityTypeConfiguration<CartItem>
{
    public void Configure(EntityTypeBuilder<CartItem> builder)
    {
        builder.HasKey(item => new { item.CartId, item.ProductId });

        builder.Property(item => item.Quantity)
               .IsRequired();

        builder.ToTable("CartItems",
                        table => table.HasCheckConstraint("CK_CartItems_Quantity_Positive", "\"Quantity\" > 0"));

        builder.HasOne(item => item.Cart)
               .WithMany(cart => cart.Items)
               .HasForeignKey(item => item.CartId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(item => item.Product)
               .WithMany()
               .HasForeignKey(item => item.ProductId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}