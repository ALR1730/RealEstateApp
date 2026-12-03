using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RealEstateApp.Core.Domain.Entities;

namespace RealEstateApp.Infrastructure.Persistence.Configurations
{
    public sealed class IdempotencyRecordConfiguration : IEntityTypeConfiguration<IdempotencyRecord>
    {
        public void Configure(EntityTypeBuilder<IdempotencyRecord> builder)
        {
            builder.ToTable("IdempotencyRecords");
            builder.HasKey(r => r.Id);

            builder.Property(r => r.Key)
                .IsRequired()
                .HasMaxLength(128);

            builder.Property(r => r.UserId)
                .IsRequired()
                .HasMaxLength(450);

            builder.Property(r => r.Route)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(r => r.RequestHash)
                .IsRequired()
                .HasMaxLength(64);

            builder.Property(r => r.StatusCode)
                .IsRequired();

            builder.Property(r => r.ResponsePayload)
                .IsRequired();

            builder.Property(r => r.CreatedAt)
                .IsRequired();

            builder.Property(r => r.ExpiresAt)
                .IsRequired();

            builder.HasIndex(r => new { r.Key, r.UserId, r.Route })
                .IsUnique();

            builder.HasIndex(r => r.ExpiresAt);
        }
    }
}
