using LegalAI.Core.Entities;
using LegalAI.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LegalAI.Infrastructure.Persistence.Configurations;

public sealed class LawyerProfileConfiguration : IEntityTypeConfiguration<LawyerProfile>
{
    public void Configure(EntityTypeBuilder<LawyerProfile> builder)
    {
        builder.ToTable("LawyerProfiles");

        builder.HasKey(profile => profile.Id);

        builder.Property(profile => profile.BarRegistrationNumber)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(profile => profile.BarRegistrationNumber)
            .IsUnique();

        builder.Property(profile => profile.RegistrationLevel)
            .HasMaxLength(100);

        builder.Property(profile => profile.ApprovalStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(profile => profile.SubmittedAt)
            .IsRequired();

        builder.Property(profile => profile.ReviewNote)
            .HasMaxLength(1000);

        builder.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<LawyerProfile>(profile => profile.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(profile => profile.ReviewedByAdminId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
