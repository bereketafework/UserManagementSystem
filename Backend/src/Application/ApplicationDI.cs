// =============================================================================
// FILE    : ApplicationDI.cs
// LAYER   : Application
// PURPOSE : `services.AddApplication()` - registers everything the Application
//           layer owns into the DI container. Called from WebAPI/Program.cs.
// WHY     : Each layer registers its own services ("composition per layer"),
//           so Program.cs stays 3 lines and layers stay independent.
// WHAT IT REGISTERS
//   - MediatR: scans this assembly and registers every IRequestHandler
//     (all *CommandHandler / *QueryHandler classes) automatically.
//   - FluentValidation: registers every AbstractValidator<T> in this assembly.
//     They run automatically via ValidationBehavior (WebAPI/Middleware).
//   - Add application services here when a feature needs a reusable service
//     (e.g. services.AddScoped<IPriceCalculator, PriceCalculator>()).
// =============================================================================
using System.Reflection;
using Application.MultiTenants.Access;
using Application.MultiTenants.Auth;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Application;

public static class ApplicationDI
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // MediatR - command / query handlers
        services.AddMediatR(cfg =>
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly()));

        // FluentValidation - request validators
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

        // Access control (roles x subscriptions) and workspace sign-in, per request
        services.AddScoped<IAccessControlService, AccessControlService>();
        services.AddScoped<WorkspaceSessionFactory>();

        return services;
    }
}
