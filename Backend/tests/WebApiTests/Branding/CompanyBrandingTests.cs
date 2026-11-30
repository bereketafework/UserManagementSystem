// =============================================================================
// FILE    : CompanyBrandingTests.cs
// LAYER   : tests -> WebApiTests -> Branding   (integration, needs PostgreSQL)
// PURPOSE : End-to-end checks of /company/branding: defaults, admin updates and
//           normalisation, validation, member permissions, logo upload / removal,
//           reset, rejected files and per-company isolation.
// =============================================================================
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Shouldly;
using WebApiTests.Fixtures;
using WebApiTests.Helpers;
using WebApiTests.Infrastructure;

namespace WebApiTests.Branding;

public sealed class CompanyBrandingTests(TestWebApplicationFactory factory) : FunctionalTestBase(factory)
{
    private const string BrandingUrl = "/user-management-service/tenant/protected/api/v1/company/branding";
    private const string LogoUrl = BrandingUrl + "/logo";
    private const string MemberRole = "user";

    private static readonly byte[] PngBytes =
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52];

    private static object ValidSettings(string primaryColor = "#0D9488") => new
    {
        displayName = "  Acme  ",
        tagline = "   ",
        welcomeMessage = "Welcome to the team!",
        primaryColor,
        sidebarStyle = "Brand",
        cornerRadius = "Large",
        fontFamily = "Serif",
        density = "Compact",
        defaultThemeMode = "Dark",
        supportEmail = "it@acme.test",
        supportUrl = "https://help.acme.test",
    };

    [Fact]
    public async Task Get_ReturnsDefaults_WhenTheCompanyNeverCustomizedAnything()
    {
        Guid tenantId = await CreateTenantAsync();

        JsonElement branding = await ReadJsonAsync(
            await Client.SendAsTenantAsync(HttpMethod.Get, BrandingUrl, null, tenantId, MemberRole));

        branding.GetProperty("companyName").GetString().ShouldStartWith("TestCompany");
        branding.GetProperty("isCustomized").GetBoolean().ShouldBeFalse();
        branding.GetProperty("primaryColor").GetString().ShouldBe("#4f46e5");
        branding.GetProperty("sidebarStyle").GetString().ShouldBe("Default");
        branding.GetProperty("cornerRadius").GetString().ShouldBe("Medium");
        branding.GetProperty("fontFamily").GetString().ShouldBe("Inter");
        branding.GetProperty("density").GetString().ShouldBe("Comfortable");
        branding.GetProperty("defaultThemeMode").GetString().ShouldBe("System");
        branding.GetProperty("logo").ValueKind.ShouldBe(JsonValueKind.Null);
        branding.GetProperty("updatedAt").ValueKind.ShouldBe(JsonValueKind.Null);
        branding.TryGetProperty("tenantId", out _).ShouldBeFalse();
    }

    [Fact]
    public async Task Admin_CanUpdateBranding_AndValuesAreNormalized()
    {
        Guid tenantId = await CreateTenantAsync();

        HttpResponseMessage update = await Client.SendAsTenantAsync(HttpMethod.Put, BrandingUrl, ValidSettings(), tenantId);
        update.StatusCode.ShouldBe(HttpStatusCode.OK);
        JsonElement saved = await ReadJsonAsync(update);

        saved.GetProperty("isCustomized").GetBoolean().ShouldBeTrue();
        saved.GetProperty("displayName").GetString().ShouldBe("Acme");
        saved.GetProperty("tagline").ValueKind.ShouldBe(JsonValueKind.Null);
        saved.GetProperty("primaryColor").GetString().ShouldBe("#0d9488");
        saved.GetProperty("sidebarStyle").GetString().ShouldBe("Brand");
        saved.GetProperty("defaultThemeMode").GetString().ShouldBe("Dark");
        saved.GetProperty("updatedAt").ValueKind.ShouldBe(JsonValueKind.String);

        // Members of the same company read exactly what the admin saved.
        JsonElement read = await ReadJsonAsync(
            await Client.SendAsTenantAsync(HttpMethod.Get, BrandingUrl, null, tenantId, MemberRole));
        read.GetProperty("displayName").GetString().ShouldBe("Acme");
        read.GetProperty("fontFamily").GetString().ShouldBe("Serif");
        read.GetProperty("supportUrl").GetString().ShouldBe("https://help.acme.test");
    }

    [Fact]
    public async Task Update_WithInvalidValues_ReturnsValidationErrorsPerField()
    {
        Guid tenantId = await CreateTenantAsync();
        var invalid = new
        {
            displayName = new string('x', 101),
            primaryColor = "teal",
            sidebarStyle = "Default",
            cornerRadius = "Medium",
            fontFamily = "Inter",
            density = "Comfortable",
            defaultThemeMode = "System",
            supportEmail = "not-an-email",
            supportUrl = "ftp://files.acme.test",
        };

        HttpResponseMessage response = await Client.SendAsTenantAsync(HttpMethod.Put, BrandingUrl, invalid, tenantId);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        JsonElement errors = (await ReadJsonAsync(response)).GetProperty("errors");
        errors.TryGetProperty("DisplayName", out _).ShouldBeTrue();
        errors.TryGetProperty("PrimaryColor", out _).ShouldBeTrue();
        errors.TryGetProperty("SupportEmail", out _).ShouldBeTrue();
        errors.TryGetProperty("SupportUrl", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Member_CanReadBranding_ButCannotChangeIt()
    {
        Guid tenantId = await CreateTenantAsync();

        (await Client.SendAsTenantAsync(HttpMethod.Get, BrandingUrl, null, tenantId, MemberRole))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
        (await Client.SendAsTenantAsync(HttpMethod.Put, BrandingUrl, ValidSettings(), tenantId, MemberRole))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        using (MultipartFormDataContent logo = LogoContent(PngBytes, "image/png", "logo.png"))
        {
            (await Client.SendAsTenantAsync(HttpMethod.Put, LogoUrl, logo, tenantId, MemberRole))
                .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }

        (await Client.SendAsTenantAsync(HttpMethod.Delete, LogoUrl, null, tenantId, MemberRole))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await Client.SendAsTenantAsync(HttpMethod.Delete, BrandingUrl, null, tenantId, MemberRole))
            .StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Logo_CanBeUploadedRemoved_AndResetRestoresDefaults()
    {
        Guid tenantId = await CreateTenantAsync();

        using MultipartFormDataContent logo = LogoContent(PngBytes, "image/png", "logo.png");
        HttpResponseMessage upload = await Client.SendAsTenantAsync(HttpMethod.Put, LogoUrl, logo, tenantId);
        upload.StatusCode.ShouldBe(HttpStatusCode.OK);
        JsonElement uploaded = (await ReadJsonAsync(upload)).GetProperty("logo");
        uploaded.GetProperty("contentType").GetString().ShouldBe("image/png");
        uploaded.GetProperty("sizeBytes").GetInt32().ShouldBe(PngBytes.Length);
        uploaded.GetProperty("dataUrl").GetString().ShouldBe($"data:image/png;base64,{Convert.ToBase64String(PngBytes)}");

        // Saving settings keeps the logo.
        JsonElement afterUpdate = await ReadJsonAsync(
            await Client.SendAsTenantAsync(HttpMethod.Put, BrandingUrl, ValidSettings(), tenantId));
        afterUpdate.GetProperty("logo").ValueKind.ShouldBe(JsonValueKind.Object);

        JsonElement removed = await ReadJsonAsync(await Client.SendAsTenantAsync(HttpMethod.Delete, LogoUrl, null, tenantId));
        removed.GetProperty("logo").ValueKind.ShouldBe(JsonValueKind.Null);
        removed.GetProperty("primaryColor").GetString().ShouldBe("#0d9488");

        JsonElement reset = await ReadJsonAsync(await Client.SendAsTenantAsync(HttpMethod.Delete, BrandingUrl, null, tenantId));
        reset.GetProperty("isCustomized").GetBoolean().ShouldBeFalse();
        reset.GetProperty("primaryColor").GetString().ShouldBe("#4f46e5");

        // Customizing again after a reset works (the single branding row is recreated).
        (await Client.SendAsTenantAsync(HttpMethod.Put, BrandingUrl, ValidSettings("#E11D48"), tenantId))
            .StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("image/jpeg", "png-bytes")]
    [InlineData("image/gif", "png-bytes")]
    [InlineData("image/svg+xml", "<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>")]
    [InlineData("image/svg+xml", "<svg xmlns=\"http://www.w3.org/2000/svg\" onload=\"alert(1)\"></svg>")]
    [InlineData("image/svg+xml", "<svg><a href=\"java&#x09;script:alert(1)\"><rect/></a></svg>")]
    [InlineData("image/svg+xml", "<html><body>not an svg</body></html>")]
    [InlineData("image/png", "oversized")]
    [InlineData("image/png", "empty")]
    public async Task Logo_InvalidFiles_AreRejectedWithAFileError(string contentType, string payload)
    {
        Guid tenantId = await CreateTenantAsync();
        byte[] content = payload switch
        {
            "png-bytes" => PngBytes,
            "oversized" => [.. PngBytes, .. new byte[512 * 1024 + 1]],
            "empty" => [],
            _ => Encoding.UTF8.GetBytes(payload),
        };

        using MultipartFormDataContent logo = LogoContent(content, contentType, "logo");
        HttpResponseMessage response = await Client.SendAsTenantAsync(HttpMethod.Put, LogoUrl, logo, tenantId);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ReadJsonAsync(response)).GetProperty("errors").TryGetProperty("File", out _).ShouldBeTrue();

        JsonElement branding = await ReadJsonAsync(await Client.SendAsTenantAsync(HttpMethod.Get, BrandingUrl, null, tenantId));
        branding.GetProperty("logo").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task Branding_IsIsolatedPerCompany()
    {
        Guid companyA = await CreateTenantAsync();
        Guid companyB = await CreateTenantAsync();

        (await Client.SendAsTenantAsync(HttpMethod.Put, BrandingUrl, ValidSettings(), companyA))
            .StatusCode.ShouldBe(HttpStatusCode.OK);

        JsonElement brandingB = await ReadJsonAsync(
            await Client.SendAsTenantAsync(HttpMethod.Get, BrandingUrl, null, companyB));
        brandingB.GetProperty("isCustomized").GetBoolean().ShouldBeFalse();
        brandingB.GetProperty("displayName").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    private static MultipartFormDataContent LogoContent(byte[] bytes, string contentType, string fileName)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { file, "file", fileName } };
    }

    private static Task<JsonElement> ReadJsonAsync(HttpResponseMessage response) =>
        response.Content.ReadFromJsonAsync<JsonElement>(JsonTestOptions.Default);
}
