// =============================================================================
// FILE    : WebAPIDependencyInjection.cs
// LAYER   : WebAPI
// PURPOSE : `services.AddWebAPI(configuration)` - registers controllers, FluentValidation,
//           ProblemDetails, Swagger with JWT documentation, JWT + platform
//           API-key authentication, authorization policies and permission
//           checks, CORS, health checks, and ICurrentUserAccessor.
// =============================================================================
using System.Text;
using System.Text.Json.Serialization;
using Application.Abstractions.Interfaces;
using Infrastructure.Security;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using WebAPI.Authorization;
using WebAPI.Middleware;
using WebAPI.Services;

namespace WebAPI;

public static class WebApiDependencyInjection
{
    public const string CorsPolicyName = "AllowSpa";

    public static IServiceCollection AddWebAPI(this IServiceCollection services, IConfiguration configuration)
    {
        // Core Web API
        services.AddHttpContextAccessor();
        services
            .AddControllers()
            .AddJsonOptions(options =>
                options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        // FluentValidation in the MediatR pipeline
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        // Exceptions -> ProblemDetails responses
        services.AddProblemDetails();
        services.AddExceptionHandler<GlobalExceptionHandler>();

        // Swagger / OpenAPI
        services.AddOpenApi();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.CustomSchemaIds(type => type.FullName?.Replace("+", ".", StringComparison.Ordinal) ?? type.Name);

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
            });

            options.AddSecurityRequirement(_ => new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecuritySchemeReference("Bearer", hostDocument: null!, externalResource: null),
                    new List<string>()
                },
            });
        });

        // Authentication (JWT issued by this service or identity provider)
        string jwtSecret = configuration["Jwt:SecretKey"] is { Length: > 0 } secret
            ? secret
            : throw new InvalidOperationException("Jwt:SecretKey configuration is missing.");

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidateAudience = true,
                    ValidAudience = configuration["Jwt:Audience"],
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSecret)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero,
                };
            })
            .AddScheme<AuthenticationSchemeOptions, PlatformApiKeyAuthenticationHandler>(
                PlatformApiKeyAuthenticationHandler.SchemeName, _ => { });

        services.Configure<PlatformOperatorOptions>(configuration.GetSection(PlatformOperatorOptions.SectionName));

        // Authorization: named policies + [HasPermission] (roles x subscriptions, live data)
        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.TenantUser, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(JwtTokenGenerator.TokenUseClaim, JwtTokenGenerator.AccessTokenUse))
            .AddPolicy(AuthorizationPolicies.AccountSession, policy => policy
                .RequireAuthenticatedUser()
                .RequireClaim(
                    JwtTokenGenerator.TokenUseClaim,
                    JwtTokenGenerator.AccessTokenUse,
                    JwtTokenGenerator.WorkspaceSelectionTokenUse))
            .AddPolicy(AuthorizationPolicies.PlatformOperator, policy => policy
                .AddAuthenticationSchemes(PlatformApiKeyAuthenticationHandler.SchemeName)
                .RequireAuthenticatedUser());

        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionAuthorizationHandler>();

        // CORS for the front-end.
        // TODO: temporarily allows every origin. Restore the origin allow-list
        // (configuration "Cors:AllowedOrigins" with policy.WithOrigins(...)) before production.
        services.AddCors(options => options.AddPolicy(CorsPolicyName, policy =>
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

        // Health checks
        services.AddHealthChecks();

        // Current user (reads JWT claims)
        services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();

        return services;
    }
}
