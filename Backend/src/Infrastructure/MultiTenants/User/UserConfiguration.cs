// =============================================================================
// FILE    : UserConfiguration.cs
// LAYER   : Infrastructure -> MultiTenants -> User
// PURPOSE : EF Core mapping of UserEntity -> "Users" table in each tenant DB,
//           plus the "UserRoles" join table (many users <-> many roles).
//           Users.Id = the global account id (central UserAccounts.Id).
// =============================================================================
using Domain.MultiTenants.Role;
using Domain.MultiTenants.User;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.MultiTenants.User;

public sealed class UserConfiguration : IEntityTypeConfiguration<UserEntity>
{
    public void Configure(EntityTypeBuilder<UserEntity> builder)
    {
        builder.ToTable("Users");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Email)
            .IsRequired()
            .HasMaxLength(UserEntity.EmailMaxLength);

        builder.Property(e => e.FullName)
            .IsRequired()
            .HasMaxLength(UserEntity.FullNameMaxLength);

        builder.Property(e => e.IsActive)
            .IsRequired();

        builder.HasIndex(e => e.Email)
            .IsUnique()
            .HasFilter("\"DeletedAt\" IS NULL");

        builder.HasIndex(e => e.IsActive);

        builder.HasMany(e => e.Roles)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "UserRoles",
                role => role.HasOne<RoleEntity>().WithMany().HasForeignKey("RoleId").OnDelete(DeleteBehavior.Cascade),
                user => user.HasOne<UserEntity>().WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade),
                join =>
                {
                    join.ToTable("UserRoles");
                    join.HasKey("UserId", "RoleId");
                    join.HasIndex("RoleId");
                });

        builder.Navigation(e => e.Roles)
            .HasField("_roles")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
