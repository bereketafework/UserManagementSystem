// =============================================================================
// FILE    : FakeEmailSender.cs
// LAYER   : tests -> WebApiTests -> Infrastructure
// PURPOSE : Captures emails sent during API integration tests so tests can
//           assert sender, recipient, tenant info, and extract the OTP.
// =============================================================================
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Application.Abstractions.Interfaces;

namespace WebApiTests.Infrastructure;

public sealed class FakeEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<EmailMessage> _sentEmails = new();

    public IReadOnlyList<EmailMessage> SentEmails => [.. _sentEmails];

    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);
        _sentEmails.Enqueue(message);
        return Task.CompletedTask;
    }

    public EmailMessage? FindLastFor(string email) =>
        _sentEmails.LastOrDefault(m => string.Equals(m.ToEmail, email, StringComparison.OrdinalIgnoreCase));

    public string ExtractOtpFor(string email)
    {
        EmailMessage message = FindLastFor(email)
            ?? throw new InvalidOperationException($"No email captured for '{email}'.");

        Match match = Regex.Match(message.PlainTextBody, @"One-Time Password:\s*(\S+)", RegexOptions.CultureInvariant);
        if (!match.Success)
        {
            throw new InvalidOperationException($"Could not find OTP in email to '{email}': {message.PlainTextBody}");
        }

        return match.Groups[1].Value;
    }

    public void Clear()
    {
        _sentEmails.Clear();
    }
}
