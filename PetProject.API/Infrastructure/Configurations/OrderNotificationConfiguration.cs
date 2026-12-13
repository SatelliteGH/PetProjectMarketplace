using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Notifications;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Infrastructure.Configurations;

public class OrderNotificationConfiguration : IEntityTypeConfiguration<OrderNotification>
{
    public void Configure(EntityTypeBuilder<OrderNotification> builder)
    {
        builder.ToTable("OrderNotifications");

        builder.HasKey(notification => notification.Id);

        builder.Property(notification => notification.Type)
               .IsRequired();

        builder.Property(notification => notification.OrderId)
               .IsRequired();

        builder.Property(notification => notification.OrderItemId)
               .IsRequired();

        builder.Property(notification => notification.CreatedAt)
               .IsRequired();

        builder.HasIndex(notification => new
                      {
                          notification.RecipientId,
                          notification.Type,
                          notification.OrderId,
                          notification.OrderItemId
                      })
               .IsUnique()
               .HasDatabaseName(ConstraintNames.OrderNotification.RecipientOrderItem);

        builder.HasIndex(notification => new { notification.RecipientId, notification.ReadAt });

        builder.HasOne(notification => notification.Recipient)
               .WithMany(user => user.Notifications)
               .HasForeignKey(notification => notification.RecipientId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}