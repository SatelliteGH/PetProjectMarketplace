using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Orders;

namespace PetProject.API.Infrastructure.Configurations;

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("OrderItems",
                        table =>
                        {
                            table.HasCheckConstraint("CK_OrderItems_Quantity_Positive", "\"Quantity\" > 0");
                            table.HasCheckConstraint("CK_OrderItems_UnitPrice_NonNegative", "\"UnitPrice\" >= 0");
                        });

        builder.HasKey(oi => oi.Id);

        builder.Property(oi => oi.ProductName)
               .HasMaxLength(200)
               .IsRequired();

        builder.Property(oi => oi.Status)
               .HasDefaultValue(OrderStatus.Pending);

        builder.Property(oi => oi.OrderId)
               .IsRequired();

        builder.Property(oi => oi.ProductId)
               .IsRequired();

        builder.Property(oi => oi.Quantity)
               .IsRequired();

        builder.Property(oi => oi.UnitPrice)
               .HasPrecision(18, 2)
               .IsRequired();


        builder.HasOne(oi => oi.Order)
               .WithMany(o => o.Items)
               .HasForeignKey(oi => oi.OrderId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(oi => oi.Product)
               .WithMany(p => p.OrderItems)
               .HasForeignKey(oi => oi.ProductId)
               .OnDelete(DeleteBehavior.SetNull);
    }
}