// =============================================================================
// FILE    : SmtpEmailSender.cs
// LAYER   : Infrastructure -> Email
// PURPOSE : Sends transactional emails via MailKit SMTP from Email:FromAddress.
//           In Development/Test, if SMTP is disabled or credentials are still
//           placeholders, the email is NOT sent: a warning with the reason and
//           the email body is logged instead. Any SMTP failure is logged as an
//           error with the failing stage (connect/authenticate/send), the
//           server's reply and the full exception, then rethrown.
// =============================================================================
using System.Text;
using Application.Abstractions.Interfaces;
using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Infrastructure.Email;

public sealed class SmtpEmailSender(
    IOptions<EmailOptions> options,
    IHostEnvironment hostEnvironment,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private const string PlaceholderValue = "CHANGE_ME";

    private readonly EmailOptions _options = options.Value;

    public async Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        string? notConfiguredReason = GetNotConfiguredReason();
        if (notConfiguredReason is not null)
        {
            if (hostEnvironment.IsDevelopment() || hostEnvironment.IsEnvironment("Test"))
            {
                logger.LogWarning(
                    "Email NOT sent (dev fallback): {Reason}. From={From}, To={To}, Subject={Subject}\n{Body}",
                    notConfiguredReason,
                    string.IsNullOrWhiteSpace(_options.FromAddress) ? "dev-sender@localhost" : _options.FromAddress,
                    message.ToEmail,
                    message.Subject,
                    message.PlainTextBody);
                return;
            }

            logger.LogError(
                "Email NOT sent: {Reason}. To={To}, Subject={Subject}",
                notConfiguredReason,
                message.ToEmail,
                message.Subject);
            throw new InvalidOperationException($"Email delivery is not properly configured: {notConfiguredReason}.");
        }

        var mimeMessage = new MimeMessage();
        mimeMessage.From.Add(new MailboxAddress(_options.FromName, _options.FromAddress));
        mimeMessage.To.Add(new MailboxAddress(message.ToName, message.ToEmail));
        mimeMessage.Subject = message.Subject;

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = message.HtmlBody,
            TextBody = message.PlainTextBody,
        };
        mimeMessage.Body = bodyBuilder.ToMessageBody();

        SecureSocketOptions socketOptions = ResolveSocketOptions();

        // Record the SMTP conversation so a failure log shows exactly what the server replied.
        using var transcript = new MemoryStream();
        using var protocolLogger = new ProtocolLogger(transcript, leaveOpen: true) { RedactSecrets = true };
        using var client = new SmtpClient(protocolLogger);
        var context = new SmtpFailureContext(socketOptions, message, transcript);

        await RunSmtpStepAsync("connect", () => client.ConnectAsync(_options.SmtpHost, _options.SmtpPort, socketOptions, cancellationToken), context);

        if (!string.IsNullOrWhiteSpace(_options.Username))
        {
            await RunSmtpStepAsync("authenticate", () => client.AuthenticateAsync(_options.Username, _options.Password, cancellationToken), context);
        }

        await RunSmtpStepAsync("send", () => client.SendAsync(mimeMessage, cancellationToken), context);

        try
        {
            await client.DisconnectAsync(quit: true, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The message was already accepted by the server; a failed QUIT is not a delivery failure.
            logger.LogWarning(ex, "Email sent but SMTP disconnect failed. To={To}, Subject={Subject}", message.ToEmail, message.Subject);
        }

        logger.LogInformation("Sent email '{Subject}' from {From} to {To}.", message.Subject, _options.FromAddress, message.ToEmail);
    }

    private sealed record SmtpFailureContext(SecureSocketOptions SocketOptions, EmailMessage Message, MemoryStream Transcript);

    private async Task RunSmtpStepAsync(string stage, Func<Task> step, SmtpFailureContext context)
    {
        try
        {
            await step();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogDeliveryFailure(ex, stage, context);
            throw;
        }
    }

    /// <summary>
    /// Server replies plus client SMTP commands from the protocol log. Client lines that are not
    /// commands (the message body, which contains the OTP) are dropped; AUTH secrets are redacted
    /// by MailKit's ProtocolLogger.
    /// </summary>
    private static string BuildTranscript(MemoryStream transcript)
    {
        string[] commandVerbs = ["EHLO", "HELO", "STARTTLS", "AUTH", "MAIL", "RCPT", "DATA", "BDAT", "RSET", "QUIT"];
        string raw = Encoding.UTF8.GetString(transcript.ToArray());

        IEnumerable<string> lines = raw
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
            .Where(line => line.StartsWith("S: ", StringComparison.Ordinal)
                || line.StartsWith("Connected to ", StringComparison.Ordinal)
                || line.StartsWith("C: ", StringComparison.Ordinal)
                    && commandVerbs.Any(v => line.AsSpan(3).StartsWith(v, StringComparison.OrdinalIgnoreCase)));

        string text = string.Join(Environment.NewLine, lines.Select(l => "    " + l));
        return text.Length == 0 ? "    (no SMTP traffic recorded)" : text;
    }

    private void LogDeliveryFailure(Exception ex, string stage, SmtpFailureContext context)
    {
        SecureSocketOptions socketOptions = context.SocketOptions;
        EmailMessage message = context.Message;

        // SmtpCommandException carries the server's reply (e.g. 535 5.7.8 for bad Gmail credentials).
        string serverReply = ex switch
        {
            SmtpCommandException cmd =>
                $"SMTP {(int)cmd.StatusCode} {cmd.StatusCode}, ErrorCode={cmd.ErrorCode}" +
                (cmd.Mailbox is null ? string.Empty : $", Mailbox={cmd.Mailbox}") +
                $", Reply=\"{cmd.Message}\"",
            SmtpProtocolException proto => $"SMTP protocol error: {proto.Message}",
            AuthenticationException auth => $"Authentication failed: {auth.Message}",
            _ => $"{ex.GetType().Name}: {ex.Message}",
        };

        logger.LogError(
            ex,
            "Email NOT sent: SMTP {Stage} failed. {ServerReply}. Host={Host}, Port={Port}, Security={Security}, Username={Username}, From={From}, To={To}, Subject={Subject}\nSMTP transcript:\n{Transcript}",
            stage,
            serverReply,
            _options.SmtpHost,
            _options.SmtpPort,
            socketOptions,
            string.IsNullOrWhiteSpace(_options.Username) ? "(none)" : _options.Username,
            _options.FromAddress,
            message.ToEmail,
            message.Subject,
            BuildTranscript(context.Transcript));
    }

    private SecureSocketOptions ResolveSocketOptions()
    {
        if (_options.SmtpPort == 465)
        {
            return SecureSocketOptions.SslOnConnect;
        }

        return _options.UseStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto;
    }

    /// <summary>Returns why SMTP cannot be used, or null when it is fully configured.</summary>
    private string? GetNotConfiguredReason()
    {
        if (!_options.Enabled)
        {
            return "Email:Enabled is false";
        }

        if (string.IsNullOrWhiteSpace(_options.FromAddress) || _options.FromAddress.Contains(PlaceholderValue, StringComparison.OrdinalIgnoreCase))
        {
            return "Email:FromAddress is empty or still a CHANGE_ME placeholder";
        }

        if (string.IsNullOrWhiteSpace(_options.SmtpHost))
        {
            return "Email:SmtpHost is empty";
        }

        if (string.IsNullOrWhiteSpace(_options.Password) || string.Equals(_options.Password, PlaceholderValue, StringComparison.OrdinalIgnoreCase))
        {
            return "Email:Password is empty or still a CHANGE_ME placeholder";
        }

        return null;
    }
}
