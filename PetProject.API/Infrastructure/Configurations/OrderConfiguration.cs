using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Orders;
using PetProject.API.Infrastructure.Persistence;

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

        builder.Property(o => o.IdempotencyKey)
               .HasMaxLength(128);

        builder.HasIndex(o => new { o.BuyerId, o.IdempotencyKey })
               .IsUnique()
               .HasFilter("\"IdempotencyKey\" IS NOT NULL")
               .HasDatabaseName(ConstraintNames.OrderIdempotencyKeyIndex);

        builder.HasOne(o => o.Buyer)
               .WithMany(u => u.Orders)
               .HasForeignKey(o => o.BuyerId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}