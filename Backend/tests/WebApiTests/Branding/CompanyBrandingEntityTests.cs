// =============================================================================
// FILE    : CompanyBrandingEntityTests.cs
// LAYER   : tests -> WebApiTests -> Branding   (pure unit tests, no database)
// PURPOSE : Verifies CompanyBrandingEntity defaults / normalisation /
//           invariants, CompanyLogoRules (content types, size, magic bytes,
//           SVG safety) and the branding validators' error keys.
// =============================================================================
using System.Text;
using Application.MultiTenants.Branding.UpdateCompanyBranding;
using Application.MultiTenants.Branding.UploadCompanyLogo;
using Domain.Common.Exceptions;
using Domain.MultiTenants.Branding;
using FluentValidation.Results;
using Shouldly;

namespace WebApiTests.Branding;

public sealed class CompanyBrandingEntityTests
{
    private const string Png = CompanyLogoRules.PngContentType;
    private const string Svg = CompanyLogoRules.SvgContentType;

    // A real 1x1 PNG.
    private static readonly byte[] PngBytes = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    private static readonly byte[] JpegBytes = [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01];

    private static readonly byte[] WebpBytes = [.. "RIFF"u8, 0x1A, 0x00, 0x00, 0x00, .. "WEBPVP8 "u8, 0x00, 0x00];

    public static TheoryData<string> UnsafeSvgs => new()
    {
        """<svg xmlns="http://www.w3.org/2000/svg"><script>alert(1)</script></svg>""",
        """<svg xmlns="http://www.w3.org/2000/svg"><SCRIPT>alert(1)</SCRIPT></svg>""",
        """<svg:svg xmlns:svg="http://www.w3.org/2000/svg"><svg:script>alert(1)</svg:script></svg:svg>""",
        """<svg xmlns="http://www.w3.org/2000/svg" onload="alert(1)"></svg>""",
        """<svg xmlns="http://www.w3.org/2000/svg"><rect ONCLICK = "alert(1)"/></svg>""",
        """<svg/onload=alert(1)>""",
        """<svg xmlns="http://www.w3.org/2000/svg"><a href="javascript:alert(1)"><text>x</text></a></svg>""",
        """<svg xmlns="http://www.w3.org/2000/svg"><a href="&#106;avascript&#58;alert(1)">x</a></svg>""",
        """<svg xmlns="http://www.w3.org/2000/svg"><a href="java&#x09;script&colon;alert(1)">x</a></svg>""",
        """<svg xmlns="http://www.w3.org/2000/svg"><foreignObject><div>x</div></foreignObject></svg>""",
        """<?xml version="1.0"?><!DOCTYPE svg [<!ENTITY x "y">]><svg xmlns="http://www.w3.org/2000/svg">&x;</svg>""",
    };

    public static TheoryData<string> SafeSvgs => new()
    {
        """<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10"><circle cx="5" cy="5" r="4" fill="#4f46e5"/></svg>""",
        "﻿  \n<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<svg xmlns=\"http://www.w3.org/2000/svg\"><rect width=\"1\" height=\"1\"/></svg>",
        """
        <?xml version="1.0" encoding="utf-8"?>
        <!-- Generator: Adobe Illustrator 27.0 -->
        <!DOCTYPE svg PUBLIC "-//W3C//DTD SVG 1.1//EN" "http://www.w3.org/Graphics/SVG/1.1/DTD/svg11.dtd">
        <svg version="1.1" id="Layer_1" xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink">
          <style>.cls-1{fill:none;stroke:#000;}</style>
          <a xlink:href="https://acme.example.com"><text class="cls-1">Online one</text></a>
        </svg>
        """,
    };

    [Fact]
    public void CreateDefault_HasDocumentedDefaultsAndNoLogo()
    {
        var branding = CompanyBrandingEntity.CreateDefault();

        branding.Id.ShouldBe(CompanyBrandingEntity.SingletonId);
        branding.DisplayName.ShouldBeNull();
        branding.Tagline.ShouldBeNull();
        branding.WelcomeMessage.ShouldBeNull();
        branding.PrimaryColor.ShouldBe("#4f46e5");
        branding.SidebarStyle.ShouldBe(SidebarStyle.Default);
        branding.CornerRadius.ShouldBe(CornerRadius.Medium);
        branding.FontFamily.ShouldBe(BrandFontFamily.Inter);
        branding.Density.ShouldBe(UiDensity.Comfortable);
        branding.DefaultThemeMode.ShouldBe(ThemeMode.System);
        branding.SupportEmail.ShouldBeNull();
        branding.SupportUrl.ShouldBeNull();
        branding.HasLogo.ShouldBeFalse();
    }

    [Fact]
    public void UpdateSettings_TrimsTextsClearsBlanksAndLowercasesColor()
    {
        var branding = CompanyBrandingEntity.CreateDefault();

        branding.UpdateSettings(new CompanyBrandingSettings(
            "  Acme  ",
            "   ",
            "",
            "  #ABCDEF ",
            SidebarStyle.Brand,
            CornerRadius.Large,
            BrandFontFamily.Rounded,
            UiDensity.Compact,
            ThemeMode.Dark,
            " help@acme.com ",
            " https://acme.example.com/help "));

        branding.DisplayName.ShouldBe("Acme");
        branding.Tagline.ShouldBeNull();
        branding.WelcomeMessage.ShouldBeNull();
        branding.PrimaryColor.ShouldBe("#abcdef");
        branding.SidebarStyle.ShouldBe(SidebarStyle.Brand);
        branding.CornerRadius.ShouldBe(CornerRadius.Large);
        branding.FontFamily.ShouldBe(BrandFontFamily.Rounded);
        branding.Density.ShouldBe(UiDensity.Compact);
        branding.DefaultThemeMode.ShouldBe(ThemeMode.Dark);
        branding.SupportEmail.ShouldBe("help@acme.com");
        branding.SupportUrl.ShouldBe("https://acme.example.com/help");
    }

    [Fact]
    public void UpdateSettings_InvalidValue_ThrowsAndLeavesEntityUnchanged()
    {
        var branding = CompanyBrandingEntity.CreateDefault();
        CompanyBrandingSettings valid = ValidSettings();

        CompanyBrandingSettings[] invalid =
        [
            valid with { DisplayName = new string('a', CompanyBrandingEntity.DisplayNameMaxLength + 1) },
            valid with { Tagline = new string('a', CompanyBrandingEntity.TaglineMaxLength + 1) },
            valid with { WelcomeMessage = new string('a', CompanyBrandingEntity.WelcomeMessageMaxLength + 1) },
            valid with { PrimaryColor = null },
            valid with { PrimaryColor = "#12345" },
            valid with { PrimaryColor = "#12345g" },
            valid with { PrimaryColor = "4f46e5" },
            valid with { SidebarStyle = (SidebarStyle)99 },
            valid with { CornerRadius = 0 },
            valid with { SupportEmail = "not-an-email" },
            valid with { SupportUrl = "ftp://acme.example.com" },
            valid with { SupportUrl = "/relative/path" },
        ];

        foreach (CompanyBrandingSettings settings in invalid)
        {
            Should.Throw<BadRequestException>(() => branding.UpdateSettings(settings), settings.ToString());
        }

        branding.DisplayName.ShouldBeNull();
        branding.PrimaryColor.ShouldBe(CompanyBrandingEntity.DefaultPrimaryColor);
        branding.SidebarStyle.ShouldBe(SidebarStyle.Default);
    }

    [Fact]
    public void SetLogo_StoresCopyAndNormalizedContentType_RemoveLogoClearsIt()
    {
        var branding = CompanyBrandingEntity.CreateDefault();
        byte[] upload = [.. PngBytes];

        branding.SetLogo(upload, " IMAGE/PNG; charset=binary ");
        upload[0] = 0;

        branding.HasLogo.ShouldBeTrue();
        branding.LogoContentType.ShouldBe(Png);
        branding.LogoContent.ShouldNotBeNull().SequenceEqual(PngBytes).ShouldBeTrue();

        branding.RemoveLogo();

        branding.HasLogo.ShouldBeFalse();
        branding.LogoContent.ShouldBeNull();
        branding.LogoContentType.ShouldBeNull();
    }

    [Fact]
    public void SetLogo_InvalidFile_ThrowsBadRequest()
    {
        var branding = CompanyBrandingEntity.CreateDefault();

        Should.Throw<BadRequestException>(() => branding.SetLogo(JpegBytes, Png));
        branding.HasLogo.ShouldBeFalse();
    }

    [Fact]
    public void LogoRules_AcceptMatchingImages()
    {
        CompanyLogoRules.GetValidationError(PngBytes, Png).ShouldBeNull();
        CompanyLogoRules.GetValidationError(JpegBytes, CompanyLogoRules.JpegContentType).ShouldBeNull();
        CompanyLogoRules.GetValidationError(WebpBytes, CompanyLogoRules.WebpContentType).ShouldBeNull();
        CompanyLogoRules.GetValidationError(PngBytes, "Image/PNG").ShouldBeNull();
    }

    [Fact]
    public void LogoRules_RejectEmptyOversizedUnsupportedAndMismatchedFiles()
    {
        CompanyLogoRules.GetValidationError([], Png).ShouldBe(CompanyLogoRules.EmptyFileMessage);

        byte[] oversized = new byte[CompanyLogoRules.MaxSizeBytes + 1];
        PngBytes.CopyTo(oversized, 0);
        CompanyLogoRules.GetValidationError(oversized, Png).ShouldBe(CompanyLogoRules.TooLargeMessage);

        byte[] maxSize = new byte[CompanyLogoRules.MaxSizeBytes];
        PngBytes.CopyTo(maxSize, 0);
        CompanyLogoRules.GetValidationError(maxSize, Png).ShouldBeNull();

        CompanyLogoRules.GetValidationError(PngBytes, "image/gif").ShouldBe(CompanyLogoRules.InvalidFileMessage);
        CompanyLogoRules.GetValidationError(PngBytes, null).ShouldBe(CompanyLogoRules.InvalidFileMessage);
        CompanyLogoRules.GetValidationError(PngBytes, "application/octet-stream").ShouldBe(CompanyLogoRules.InvalidFileMessage);

        CompanyLogoRules.GetValidationError(JpegBytes, Png).ShouldNotBeNull().ShouldContain("not a valid PNG image");
        CompanyLogoRules.GetValidationError(PngBytes, CompanyLogoRules.JpegContentType).ShouldNotBeNull().ShouldContain("JPEG");
        CompanyLogoRules.GetValidationError(PngBytes, CompanyLogoRules.WebpContentType).ShouldNotBeNull().ShouldContain("WEBP");
        CompanyLogoRules.GetValidationError(PngBytes, Svg).ShouldNotBeNull().ShouldContain("SVG");
    }

    [Theory]
    [MemberData(nameof(SafeSvgs))]
    public void LogoRules_AcceptSafeSvg(string svg)
    {
        CompanyLogoRules.GetValidationError(Encoding.UTF8.GetBytes(svg), Svg).ShouldBeNull();
    }

    [Theory]
    [MemberData(nameof(UnsafeSvgs))]
    public void LogoRules_RejectUnsafeSvg(string svg)
    {
        CompanyLogoRules.GetValidationError(Encoding.UTF8.GetBytes(svg), Svg).ShouldBe(CompanyLogoRules.UnsafeSvgMessage);
    }

    [Theory]
    [InlineData("<html><body>not an svg</body></html>")]
    [InlineData("plain text")]
    [InlineData("<svgfoo></svgfoo>")]
    [InlineData("<!-- unterminated comment <svg></svg>")]
    public void LogoRules_RejectSvgWithoutSvgRoot(string text)
    {
        CompanyLogoRules.GetValidationError(Encoding.UTF8.GetBytes(text), Svg)
            .ShouldNotBeNull().ShouldContain("not a valid SVG image");
    }

    [Fact]
    public void LogoRules_RejectSvgThatIsNotUtf8()
    {
        byte[] latin1 = [.. "<svg>"u8, 0xE9, 0xFF, .. "</svg>"u8];

        CompanyLogoRules.GetValidationError(latin1, Svg).ShouldNotBeNull().ShouldContain("not a valid SVG image");
    }

    [Fact]
    public void UpdateValidator_KeysErrorsByPascalCasePropertyName()
    {
        var command = new UpdateCompanyBrandingCommand(
            new string('a', CompanyBrandingEntity.DisplayNameMaxLength + 1),
            new string('a', CompanyBrandingEntity.TaglineMaxLength + 1),
            new string('a', CompanyBrandingEntity.WelcomeMessageMaxLength + 1),
            "blue",
            (SidebarStyle)99,
            0,
            (BrandFontFamily)42,
            (UiDensity)7,
            (ThemeMode)5,
            "not-an-email",
            "javascript:alert(1)");

        ValidationResult result = new UpdateCompanyBrandingCommandValidator().Validate(command);

        result.Errors.Select(e => e.PropertyName).Distinct().ShouldBe(
        [
            nameof(command.DisplayName), nameof(command.Tagline), nameof(command.WelcomeMessage),
            nameof(command.PrimaryColor), nameof(command.SidebarStyle), nameof(command.CornerRadius),
            nameof(command.FontFamily), nameof(command.Density), nameof(command.DefaultThemeMode),
            nameof(command.SupportEmail), nameof(command.SupportUrl),
        ], ignoreOrder: true);
    }

    [Fact]
    public void UpdateValidator_ValidatesNormalizedValues()
    {
        var command = new UpdateCompanyBrandingCommand(
            "  " + new string('a', CompanyBrandingEntity.DisplayNameMaxLength) + "  ",
            "   ",
            null,
            "  #ABCDEF  ",
            SidebarStyle.Tinted,
            CornerRadius.Sharp,
            BrandFontFamily.Serif,
            UiDensity.Comfortable,
            ThemeMode.Light,
            "",
            " http://acme.example.com ");

        new UpdateCompanyBrandingCommandValidator().Validate(command).IsValid.ShouldBeTrue();

        ValidationResult missingColor = new UpdateCompanyBrandingCommandValidator().Validate(command with { PrimaryColor = "  " });
        missingColor.Errors.ShouldHaveSingleItem().PropertyName.ShouldBe(nameof(command.PrimaryColor));
    }

    [Fact]
    public void UploadValidator_ReportsProblemsUnderFileKey()
    {
        var validator = new UploadCompanyLogoCommandValidator();

        validator.Validate(new UploadCompanyLogoCommand(PngBytes, Png, "logo.png")).IsValid.ShouldBeTrue();

        ValidationFailure failure = validator.Validate(new UploadCompanyLogoCommand(JpegBytes, Png, "logo.png"))
            .Errors.ShouldHaveSingleItem();
        failure.PropertyName.ShouldBe("File");

        validator.Validate(new UploadCompanyLogoCommand([], null, null)).Errors.ShouldHaveSingleItem()
            .ErrorMessage.ShouldBe(CompanyLogoRules.EmptyFileMessage);
    }

    private static CompanyBrandingSettings ValidSettings() => new(
        "Acme",
        "We build things",
        "Welcome!",
        "#112233",
        SidebarStyle.Tinted,
        CornerRadius.Small,
        BrandFontFamily.System,
        UiDensity.Compact,
        ThemeMode.Light,
        "help@acme.com",
        "https://acme.example.com");
}
