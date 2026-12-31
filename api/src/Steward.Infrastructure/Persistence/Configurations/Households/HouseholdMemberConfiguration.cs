using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Steward.Domain.Households;

namespace Steward.Infrastructure.Persistence.Configurations.Households;

internal sealed class HouseholdMemberConfiguration
    : IEntityTypeConfiguration<HouseholdMember>
{
    public void Configure(EntityTypeBuilder<HouseholdMember> builder)
    {
        builder.ToTable("household_members", table =>
            table.HasCheckConstraint(
                "ck_household_members_role",
                "role IN (1, 2)"));

        builder.HasKey(member => member.Id);

        builder.Property(member => member.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(member => member.HouseholdId)
            .HasColumnName("household_id")
            .IsRequired();

        builder.Property(member => member.UserId)
            .HasColumnName("user_id")
            .IsRequired();

        builder.Property(member => member.Role)
            .HasColumnName("role")
            .HasConversion<int>()
            .IsRequired();

        builder.Property(member => member.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasIndex(member => new
        {
            member.HouseholdId,
            member.UserId
        })
        .IsUnique()
        .HasDatabaseName("IX_household_members_household_id_user_id");

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(member => member.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
