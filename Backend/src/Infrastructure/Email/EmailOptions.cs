// =============================================================================
// FILE    : EmailOptions.cs
// LAYER   : Infrastructure -> Email
// PURPOSE : Strongly-typed SMTP settings bound from the "Email" section.
// =============================================================================
namespace Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    public bool Enabled { get; init; } = true;

    public string FromAddress { get; init; } = string.Empty;

    public string FromName { get; init; } = "User Management System";

    public string SmtpHost { get; init; } = string.Empty;

    public int SmtpPort { get; init; } = 587;

    public bool UseStartTls { get; init; } = true;

    public string Username { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;
}
