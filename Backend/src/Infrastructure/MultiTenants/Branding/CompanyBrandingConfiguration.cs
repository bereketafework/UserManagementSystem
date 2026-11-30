// =============================================================================
// FILE    : CompanyBrandingConfiguration.cs
// LAYER   : Infrastructure -> MultiTenants -> Branding
// PURPOSE : EF Core mapping of CompanyBrandingEntity -> "CompanyBranding"
//           table in each tenant DB (at most one row, key = SingletonId).
//           Enums are stored as their names (readable, safe to reorder), the
//           logo as PostgreSQL bytea.
// =============================================================================
using Domain.MultiTenants.Branding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.MultiTenants.Branding;

public sealed class CompanyBrandingConfiguration : IEntityTypeConfiguration<CompanyBrandingEntity>
{
    // Longest enum name today is "Comfortable" (11); leaves room for new values.
    private const int EnumMaxLength = 20;

    public void Configure(EntityTypeBuilder<CompanyBrandingEntity> builder)
    {
        builder.ToTable("CompanyBranding");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.DisplayName)
            .HasMaxLength(CompanyBrandingEntity.DisplayNameMaxLength);

        builder.Property(e => e.Tagline)
            .HasMaxLength(CompanyBrandingEntity.TaglineMaxLength);

        builder.Property(e => e.WelcomeMessage)
            .HasMaxLength(CompanyBrandingEntity.WelcomeMessageMaxLength);

        builder.Property(e => e.PrimaryColor)
            .IsRequired()
            .HasMaxLength(CompanyBrandingEntity.PrimaryColorLength);

        builder.Property(e => e.SidebarStyle)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(EnumMaxLength);

        builder.Property(e => e.CornerRadius)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(EnumMaxLength);

        builder.Property(e => e.FontFamily)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(EnumMaxLength);

        builder.Property(e => e.Density)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(EnumMaxLength);

        builder.Property(e => e.DefaultThemeMode)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(EnumMaxLength);

        builder.Property(e => e.SupportEmail)
            .HasMaxLength(CompanyBrandingEntity.SupportEmailMaxLength);

        builder.Property(e => e.SupportUrl)
            .HasMaxLength(CompanyBrandingEntity.SupportUrlMaxLength);

        builder.Property(e => e.LogoContent)
            .HasColumnType("bytea");

        builder.Property(e => e.LogoContentType)
            .HasMaxLength(CompanyLogoRules.ContentTypeMaxLength);
    }
}
