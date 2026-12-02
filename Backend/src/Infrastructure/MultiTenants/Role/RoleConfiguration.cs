// =============================================================================
// FILE    : RoleConfiguration.cs
// LAYER   : Infrastructure -> MultiTenants -> Role
// PURPOSE : EF Core mapping of RoleEntity -> "Roles" table in every tenant DB.
//           Permissions are a PostgreSQL text[] column. The system roles are
//           seeded with fixed ids (HasData), so every tenant database - old or
//           newly provisioned - gets them through its migrations.
// =============================================================================
using Domain.MultiTenants.Role;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.MultiTenants.Role;

public sealed class RoleConfiguration : IEntityTypeConfiguration<RoleEntity>
{
    private static readonly DateTime SeededAt = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

    public void Configure(EntityTypeBuilder<RoleEntity> builder)
    {
        builder.ToTable("Roles");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name).IsRequired().HasMaxLength(RoleEntity.NameMaxLength);
        builder.Property(e => e.Description).HasMaxLength(RoleEntity.DescriptionMaxLength);
        builder.Property(e => e.IsSystem).IsRequired();
        builder.Property(e => e.GrantsAllPermissions).IsRequired();
        builder.PrimitiveCollection(e => e.Permissions).IsRequired();

        builder.HasIndex(e => e.Name)
            .IsUnique()
            .HasFilter("\"DeletedAt\" IS NULL");

        builder.HasData(
            new
            {
                Id = SystemRoles.AdministratorId,
                Name = SystemRoles.AdministratorName,
                Description = (string?)"Full access to every product the company subscribes to.",
                IsSystem = true,
                GrantsAllPermissions = true,
                Permissions = new List<string>(),
                CreatedAt = SeededAt,
            },
            new
            {
                Id = SystemRoles.MemberId,
                Name = SystemRoles.MemberName,
                Description = (string?)"Can see the people of the company.",
                IsSystem = true,
                GrantsAllPermissions = false,
                Permissions = SystemRoles.MemberPermissions.ToList(),
                CreatedAt = SeededAt,
            });
    }
}
