// =============================================================================
// FILE    : TenantEmailTemplates.cs
// LAYER   : Application -> Common -> Email
// PURPOSE : Builds HTML and plain-text transactional emails for company
//           registration and user registration one-time passwords (OTP).
//           People sign in with their COMPANY NAME - no tenant id is shown.
// =============================================================================
using System.Globalization;
using System.Net;
using Application.Abstractions.Interfaces;
using Domain.MultiTenants.User;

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
        string encodedCompany = WebUtility.HtmlEncode(companyName);
        string encodedName = WebUtility.HtmlEncode(adminFullName);
        string encodedEmail = WebUtility.HtmlEncode(adminEmail);
        string encodedOtp = WebUtility.HtmlEncode(oneTimePassword);
        string expiryText = expiryHours.ToString(CultureInfo.InvariantCulture);

        string htmlBody =
            $"<p>Hello {encodedName},</p>" +
            $"<p>Your company <strong>{encodedCompany}</strong> has been registered successfully.</p>" +
            $"<ul>" +
            $"<li><strong>Company name:</strong> {encodedCompany}</li>" +
            $"<li><strong>Email:</strong> {encodedEmail}</li>" +
            $"<li><strong>One-Time Password:</strong> <code>{encodedOtp}</code></li>" +
            $"<li><strong>Expires In:</strong> {expiryText} hours</li>" +
            $"</ul>" +
            $"<p>Sign in with your company name, your email and this one-time password, then choose your own password.</p>";

        string plainTextBody =
            $"Hello {adminFullName},\n\n" +
            $"Your company \"{companyName}\" has been registered successfully.\n\n" +
            $"Company name: {companyName}\n" +
            $"Email: {adminEmail}\n" +
            $"One-Time Password: {oneTimePassword}\n" +
            $"Expires In: {expiryText} hours\n\n" +
            $"Sign in with your company name, your email and this one-time password, then choose your own password.\n";

        return new EmailMessage(adminEmail, adminFullName, subject, htmlBody, plainTextBody);
    }

    public static EmailMessage BuildUserRegistrationOtpEmail(
        string companyName,
        string userEmail,
        string userFullName,
        UserRole role,
        string oneTimePassword,
        int expiryHours)
    {
        string subject = $"You have been invited to {companyName} - Your One-Time Password";
        string encodedCompany = WebUtility.HtmlEncode(companyName);
        string encodedName = WebUtility.HtmlEncode(userFullName);
        string encodedEmail = WebUtility.HtmlEncode(userEmail);
        string encodedOtp = WebUtility.HtmlEncode(oneTimePassword);
        string roleName = role.ToString();
        string expiryText = expiryHours.ToString(CultureInfo.InvariantCulture);

        string htmlBody =
            $"<p>Hello {encodedName},</p>" +
            $"<p>You have been added to <strong>{encodedCompany}</strong> as a <strong>{WebUtility.HtmlEncode(roleName)}</strong>.</p>" +
            $"<ul>" +
            $"<li><strong>Company name:</strong> {encodedCompany}</li>" +
            $"<li><strong>Email:</strong> {encodedEmail}</li>" +
            $"<li><strong>One-Time Password:</strong> <code>{encodedOtp}</code></li>" +
            $"<li><strong>Expires In:</strong> {expiryText} hours</li>" +
            $"</ul>" +
            $"<p>Sign in with the company name <strong>{encodedCompany}</strong>, your email and this one-time password, then choose your own password.</p>";

        string plainTextBody =
            $"Hello {userFullName},\n\n" +
            $"You have been added to \"{companyName}\" as a {roleName}.\n\n" +
            $"Company name: {companyName}\n" +
            $"Email: {userEmail}\n" +
            $"One-Time Password: {oneTimePassword}\n" +
            $"Expires In: {expiryText} hours\n\n" +
            $"Sign in with the company name \"{companyName}\", your email and this one-time password, then choose your own password.\n";

        return new EmailMessage(userEmail, userFullName, subject, htmlBody, plainTextBody);
    }
}
