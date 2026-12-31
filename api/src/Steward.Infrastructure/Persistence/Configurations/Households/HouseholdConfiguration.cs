using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Steward.Domain.Households;

namespace Steward.Infrastructure.Persistence.Configurations.Households;

internal sealed class HouseholdConfiguration
    : IEntityTypeConfiguration<Household>
{
    public void Configure(EntityTypeBuilder<Household> builder)
    {
        builder.ToTable("households");

        builder.HasKey(household => household.Id);

        builder.Property(household => household.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(household => household.Name)
            .HasColumnName("name")
            .HasMaxLength(Household.MaxNameLength)
            .IsRequired();

        builder.Property(household => household.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.Property(household => household.Version)
            .HasColumnName("version")
            .IsConcurrencyToken()
            .ValueGeneratedNever()
            .IsRequired();

        builder.HasMany(household => household.Members)
            .WithOne()
            .HasForeignKey(member => member.HouseholdId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(household => household.Members)
            .HasField("_members")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
