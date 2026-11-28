// =============================================================================
// FILE    : WebAPIDependencyInjection.cs
// LAYER   : WebAPI
// PURPOSE : `services.AddWebAPI(configuration)` - registers everything the HTTP
//           layer needs:
//             - Controllers + JSON enums as strings ("Draft" not 0)
//             - ValidationBehavior (runs FluentValidation before handlers)
//             - GlobalExceptionHandler + ProblemDetails (RFC 7807 errors)
//             - Swagger / OpenAPI with a "Bearer" JWT button
//             - JWT authentication (Jwt:Issuer / Audience / SecretKey)
//             - Authorization policies (AuthorizationPolicies.cs)
//             - CORS policy for the SPA front-end (Cors:AllowedOrigins)
//             - Health checks (/health, used by Docker HEALTHCHECK)
//             - ICurrentUserAccessor implementation
// WHY     : Keeps Program.cs tiny and puts every HTTP concern in one file.
// =============================================================================
using System.Text;
using System.Text.Json.Serialization;
using Application.Abstractions.Interfaces;
using MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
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

        // Authentication (JWT issued by your identity provider)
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
            });
        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.TenantAdministrator, policy => policy
                .RequireAuthenticatedUser()
                .RequireRole(AuthorizationPolicies.TenantAdministratorRole));

        // CORS for the front-end
        string[] allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
        services.AddCors(options => options.AddPolicy(CorsPolicyName, policy =>
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

        // Health checks
        services.AddHealthChecks();

        // Current user (reads JWT claims)
        services.AddScoped<ICurrentUserAccessor, CurrentUserAccessor>();

        return services;
    }
}
