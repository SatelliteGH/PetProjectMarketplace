using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Carts;

namespace PetProject.API.Infrastructure.Configurations;

public class CartConfiguration : IEntityTypeConfiguration<Cart>
{
    public void Configure(EntityTypeBuilder<Cart> builder)
    {
        builder.ToTable("Carts");

        builder.HasKey(cart => cart.Id);

        builder.HasOne(cart => cart.Buyer)
               .WithMany(user => user.Carts)
               .HasForeignKey(cart => cart.BuyerId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}