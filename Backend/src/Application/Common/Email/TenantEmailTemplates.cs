// =============================================================================
// FILE    : TenantEmailTemplates.cs
// LAYER   : Application -> Common -> Email
// PURPOSE : Onboarding emails. Two cases for each flow:
//             - NEW account      : contains a one-time password (choose a
//                                  password on first sign-in)
//             - EXISTING account : the same person joined / registered another
//                                  company; they sign in with their password
//                                  and choose the company
//           The plain-text "One-Time Password: <otp>" line format is relied on
//           by tests - keep it.
// =============================================================================
using System.Globalization;
using System.Net;
using Application.Abstractions.Interfaces;

namespace Application.Common.Email;

internal static class TenantEmailTemplates
{
    public static EmailMessage BuildCompanyRegistrationOtpEmail(
        string companyName,
        string adminEmail,
        string adminFullName,
        string oneTimePassword,
        int expiryHours)
    {
        string subject = $"Welcome to {companyName} - Your One-Time Password";
        string intro = $"Your company \"{companyName}\" has been registered successfully and you are its Administrator.";

        return BuildOtpEmail(subject, intro, companyName, adminEmail, adminFullName, oneTimePassword, expiryHours);
    }

    public static EmailMessage BuildCompanyRegisteredForExistingAccountEmail(
        string companyName,
        string adminEmail,
        string adminFullName)
    {
        string subject = $"{companyName} is ready";
        string intro = $"Your company \"{companyName}\" has been registered successfully and you are its Administrator.";

        return BuildExistingAccountEmail(subject, intro, companyName, adminEmail, adminFullName);
    }

    public static EmailMessage BuildUserInvitationOtpEmail(
        string companyName,
        string userEmail,
        string userFullName,
        IReadOnlyCollection<string> roleNames,
        string oneTimePassword,
        int expiryHours)
    {
        string subject = $"You have been invited to {companyName} - Your One-Time Password";
        string intro = $"You have been added to \"{companyName}\" as {JoinRoles(roleNames)}.";

        return BuildOtpEmail(subject, intro, companyName, userEmail, userFullName, oneTimePassword, expiryHours);
    }

    public static EmailMessage BuildAddedToCompanyEmail(
        string companyName,
        string userEmail,
        string userFullName,
        IReadOnlyCollection<string> roleNames)
    {
        string subject = $"You have been added to {companyName}";
        string intro = $"You have been added to \"{companyName}\" as {JoinRoles(roleNames)}.";

        return BuildExistingAccountEmail(subject, intro, companyName, userEmail, userFullName);
    }

    private static EmailMessage BuildOtpEmail(
        string subject,
        string intro,
        string companyName,
        string email,
        string fullName,
        string oneTimePassword,
        int expiryHours)
    {
        string expiryText = expiryHours.ToString(CultureInfo.InvariantCulture);
        const string Instructions = "Sign in with your email and this one-time password, then choose your own password.";

        string htmlBody =
            $"<p>Hello {Encode(fullName)},</p>" +
            $"<p>{Encode(intro)}</p>" +
            "<ul>" +
            $"<li><strong>Company name:</strong> {Encode(companyName)}</li>" +
            $"<li><strong>Email:</strong> {Encode(email)}</li>" +
            $"<li><strong>One-Time Password:</strong> <code>{Encode(oneTimePassword)}</code></li>" +
            $"<li><strong>Expires In:</strong> {expiryText} hours</li>" +
            "</ul>" +
            $"<p>{Instructions}</p>";

        string plainTextBody =
            $"Hello {fullName},\n\n" +
            $"{intro}\n\n" +
            $"Company name: {companyName}\n" +
            $"Email: {email}\n" +
            $"One-Time Password: {oneTimePassword}\n" +
            $"Expires In: {expiryText} hours\n\n" +
            $"{Instructions}\n";

        return new EmailMessage(email, fullName, subject, htmlBody, plainTextBody);
    }

    private static EmailMessage BuildExistingAccountEmail(
        string subject,
        string intro,
        string companyName,
        string email,
        string fullName)
    {
        string instructions =
            $"Sign in with your email and your existing password, then choose \"{companyName}\". " +
            "Your password is the same for every company you belong to.";

        string htmlBody =
            $"<p>Hello {Encode(fullName)},</p>" +
            $"<p>{Encode(intro)}</p>" +
            "<ul>" +
            $"<li><strong>Company name:</strong> {Encode(companyName)}</li>" +
            $"<li><strong>Email:</strong> {Encode(email)}</li>" +
            "</ul>" +
            $"<p>{Encode(instructions)}</p>";

        string plainTextBody =
            $"Hello {fullName},\n\n" +
            $"{intro}\n\n" +
            $"Company name: {companyName}\n" +
            $"Email: {email}\n\n" +
            $"{instructions}\n";

        return new EmailMessage(email, fullName, subject, htmlBody, plainTextBody);
    }

    private static string JoinRoles(IReadOnlyCollection<string> roleNames) =>
        roleNames.Count == 0 ? "a member" : string.Join(", ", roleNames);

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
