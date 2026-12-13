using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PetProject.API.Domain.Chat;
using PetProject.API.Infrastructure.Persistence;

namespace PetProject.API.Infrastructure.Configurations;

public class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessage>
{
    public void Configure(EntityTypeBuilder<ChatMessage> builder)
    {
        builder.ToTable("ChatMessages",
                        t => t.HasCheckConstraint("CK_ChatMessages_Body_NonEmpty", "length(trim(\"Body\")) > 0"));

        builder.HasKey(m => m.Id);

        builder.Property(m => m.ConversationId)
               .IsRequired();

        builder.Property(m => m.SenderId)
               .IsRequired();

        builder.Property(m => m.Body)
               .IsRequired()
               .HasMaxLength(2000);

        builder.Property(m => m.CreatedAt)
               .IsRequired();

        builder.HasIndex(m => new { m.ConversationId, m.CreatedAt, m.Id });
        builder.HasIndex(m => new { m.ConversationId, m.SenderId, m.ClientMessageId })
               .IsUnique()
               .HasFilter("\"ClientMessageId\" IS NOT NULL")
               .HasDatabaseName(ConstraintNames.ChatMessageClientMessageIdIndex);

        builder.HasOne(m => m.Conversation)
               .WithMany(c => c.Messages)
               .HasForeignKey(m => m.ConversationId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.Sender)
               .WithMany(s => s.ChatMessages)
               .HasForeignKey(m => m.SenderId)
               .OnDelete(DeleteBehavior.Restrict);
    }
}