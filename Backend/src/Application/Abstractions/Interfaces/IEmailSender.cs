// =============================================================================
// FILE    : IEmailSender.cs
// LAYER   : Application -> Abstractions -> Interfaces
// PURPOSE : Abstraction for sending transactional emails (OTP onboarding).
// IMPL    : Infrastructure/Email/SmtpEmailSender.cs
// =============================================================================
namespace Application.Abstractions.Interfaces;

public sealed record EmailMessage(
    string ToEmail,
    string ToName,
    string Subject,
    string HtmlBody,
    string PlainTextBody);

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default);
}
