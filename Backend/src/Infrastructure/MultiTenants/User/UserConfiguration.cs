// =============================================================================
// FILE    : UserConfiguration.cs
// LAYER   : Infrastructure -> MultiTenants -> User
// PURPOSE : EF Core mapping of UserEntity -> "Users" table in each tenant DB.
// =============================================================================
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

        builder.Property(e => e.Email)
            .IsRequired()
            .HasMaxLength(UserEntity.EmailMaxLength);

        builder.Property(e => e.FullName)
            .IsRequired()
            .HasMaxLength(UserEntity.FullNameMaxLength);

        builder.Property(e => e.Role)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(e => e.PasswordHash)
            .HasMaxLength(UserEntity.PasswordHashMaxLength);

        builder.Property(e => e.OneTimePasswordHash)
            .HasMaxLength(UserEntity.PasswordHashMaxLength);

        builder.Property(e => e.MustChangePassword)
            .IsRequired();

        builder.Property(e => e.IsActive)
            .IsRequired();

        builder.HasIndex(e => e.Email)
            .IsUnique()
            .HasFilter("\"DeletedAt\" IS NULL");

        builder.HasIndex(e => e.Role);
        builder.HasIndex(e => e.IsActive);
    }
}
