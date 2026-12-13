using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Chat;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Infrastructure.Configurations;

public class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("Conversations", t =>
        {
            t.HasCheckConstraint("CK_Conversations_BuyerId_SellerProfileId", "\"BuyerId\" <> \"SellerProfileId\"");
        });

        builder.HasKey(c => c.Id);

        builder.Property(c => c.BuyerId)
               .IsRequired();

        builder.Property(c => c.SellerProfileId)
               .IsRequired();

        builder.Property(c => c.CreatedAt)
               .IsRequired();

        builder.Property(c => c.LastMessageAt)
               .IsRequired();

        builder.HasIndex(c => new {c.BuyerId, c.SellerProfileId})
               .IsUnique()
               .HasDatabaseName(ConstraintNames.ConversationBuyerSellerIndex);

        builder.HasIndex(c => new { c.BuyerId, c.LastMessageAt });

        builder.HasIndex(c => new { c.SellerProfileId, c.LastMessageAt });

        builder.HasOne(c => c.Buyer)
               .WithMany(u => u.BuyerConversations)
               .HasForeignKey(c => c.BuyerId)
               .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.SellerProfile)
               .WithMany(s => s.Conversations)
               .HasForeignKey(c => c.SellerProfileId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}
