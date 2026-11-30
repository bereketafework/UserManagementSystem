// =============================================================================
// FILE    : TenantDatabaseNameBuilder.cs
// LAYER   : Infrastructure -> MultiTenants -> Database -> Services
// PURPOSE : Builds a deterministic, PostgreSQL-safe database name from a
//           company display name using PascalCase + "Db" suffix
//           (e.g., "Acme Trading" -> "AcmeTradingDb").
// =============================================================================
using System.Globalization;
using System.Text;
using Domain.Common.Exceptions;

namespace Infrastructure.MultiTenants.Database.Services;

public static class TenantDatabaseNameBuilder
{
    private const int MaxPostgreSqlIdentifierLength = 63;
    private const string DatabaseSuffix = "Db";
    private const string DigitPrefix = "Company";

    public static string Build(string companyName)
    {
        if (string.IsNullOrWhiteSpace(companyName))
        {
            throw new BadRequestException("Company name is required to build a database name.");
        }

        string decomposed = companyName.Trim().Normalize(NormalizationForm.FormD);
        var asciiBuilder = new StringBuilder(decomposed.Length);
        bool startNewToken = true;

        foreach (char ch in decomposed)
        {
            UnicodeCategory category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsAsciiLetterOrDigit(ch))
            {
                char formatted = startNewToken && char.IsAsciiLetter(ch)
                    ? char.ToUpperInvariant(ch)
                    : ch;

                asciiBuilder.Append(formatted);
                startNewToken = false;
            }
            else
            {
                startNewToken = true;
            }
        }

        if (asciiBuilder.Length == 0)
        {
            throw new BadRequestException("Company name must contain at least one letter or digit.");
        }

        if (char.IsAsciiDigit(asciiBuilder[0]))
        {
            asciiBuilder.Insert(0, DigitPrefix);
        }

        int maxBaseLength = MaxPostgreSqlIdentifierLength - DatabaseSuffix.Length;
        if (asciiBuilder.Length > maxBaseLength)
        {
            asciiBuilder.Length = maxBaseLength;
        }

        asciiBuilder.Append(DatabaseSuffix);
        return asciiBuilder.ToString();
    }
}
