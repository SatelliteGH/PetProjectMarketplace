using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Orders;

namespace PetProject.API.Infrastructure.Configurations;

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("Orders");

        builder.HasKey(o => o.Id);

        builder.Property(o => o.DeliveryAddress)
               .HasMaxLength(255)
               .IsRequired();

        builder.Property(o => o.PaymentWay)
               .IsRequired();

        builder.HasOne(o => o.Buyer)
               .WithMany(u => u.Orders)
               .HasForeignKey(o => o.BuyerId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}