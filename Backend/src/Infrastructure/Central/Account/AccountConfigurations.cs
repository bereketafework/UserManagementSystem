// =============================================================================
// FILE    : AccountConfigurations.cs
// LAYER   : Infrastructure -> Central -> Account
// PURPOSE : EF Core mapping of global accounts and company memberships
//           (CENTRAL database). Picked up by CentralDbContext because the
//           namespace contains "Central".
//             UserAccounts      - Email is unique across the whole platform
//             TenantMemberships - one row per (account, tenant); removed with
//                                 the account or the tenant (cascade)
// =============================================================================
using Domain.Central.Account;
using Domain.Central.External.Tenant;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Central.Account;

internal sealed class UserAccountConfiguration : IEntityTypeConfiguration<UserAccountEntity>
{
    public void Configure(EntityTypeBuilder<UserAccountEntity> builder)
    {
        builder.ToTable("UserAccounts");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Email).IsRequired().HasMaxLength(UserAccountEntity.EmailMaxLength);
        builder.Property(e => e.FullName).IsRequired().HasMaxLength(UserAccountEntity.FullNameMaxLength);
        builder.Property(e => e.PasswordHash).HasMaxLength(UserAccountEntity.PasswordHashMaxLength);
        builder.Property(e => e.OneTimePasswordHash).HasMaxLength(UserAccountEntity.PasswordHashMaxLength);
        builder.Property(e => e.MustChangePassword).IsRequired();
        builder.Property(e => e.IsActive).IsRequired();

        builder.HasIndex(e => e.Email).IsUnique();
    }
}

internal sealed class TenantMembershipConfiguration : IEntityTypeConfiguration<TenantMembershipEntity>
{
    public void Configure(EntityTypeBuilder<TenantMembershipEntity> builder)
    {
        builder.ToTable("TenantMemberships");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.IsActive).IsRequired();

        builder.HasIndex(e => new { e.UserAccountId, e.TenantId }).IsUnique();
        builder.HasIndex(e => e.TenantId);

        builder.HasOne<UserAccountEntity>()
            .WithMany()
            .HasForeignKey(e => e.UserAccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<TenantEntity>()
            .WithMany()
            .HasForeignKey(e => e.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
