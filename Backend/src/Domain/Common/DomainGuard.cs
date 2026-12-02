// =============================================================================
// FILE    : DomainGuard.cs
// LAYER   : Domain -> Common
// PURPOSE : Small validation helpers shared by entities (required text, email
//           normalization, UTC dates). Violations throw BadRequestException.
// =============================================================================
using System.Globalization;
using Domain.Common.Exceptions;

namespace Domain.Common;

public static class DomainGuard
{
    public static string RequiredText(string? value, string fieldName, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BadRequestException($"{fieldName} is required.");
        }

        string trimmed = value.Trim();
        if (trimmed.Length > maxLength)
        {
            throw new BadRequestException($"{fieldName} cannot exceed {maxLength} characters.");
        }

        return trimmed;
    }

    public static string? OptionalText(string? value, string fieldName, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : RequiredText(value, fieldName, maxLength);

    // Trimmed, lower-case email. Throws when blank, too long or without '@'.
    public static string Email(string? email, int maxLength)
    {
        string normalized = CultureInfo.InvariantCulture.TextInfo.ToLower(RequiredText(email, "Email", maxLength));
        if (!normalized.Contains('@', StringComparison.Ordinal))
        {
            throw new BadRequestException("Email must be a valid email address.");
        }

        return normalized;
    }

    public static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc),
    };
}
