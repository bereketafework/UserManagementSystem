// =============================================================================
// FILE    : EmailConfiguration.cs
// LAYER   : Infrastructure -> Email
// PURPOSE : `AddEmail()` - registers EmailOptions and SmtpEmailSender.
// =============================================================================
using Application.Abstractions.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Email;

public static class EmailConfiguration
{
    public static IServiceCollection AddEmail(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<EmailOptions>(configuration.GetSection(EmailOptions.SectionName));
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        return services;
    }
}
