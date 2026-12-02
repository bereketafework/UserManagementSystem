// =============================================================================
// FILE    : Program.cs
// LAYER   : WebAPI (application entry point / composition root)
// PURPOSE : Starts the service in 4 steps:
//             1. Register services  - one call per layer
//             2. Build the app
//             3. Configure the HTTP middleware pipeline (ORDER MATTERS)
//             4. Either run a maintenance command (migrate-all-tenants) and
//                exit, or run the web server.
// WHY     : Kept short on purpose - all real configuration lives in each
//           layer's DI extension (AddApplication / AddInfrastructure / AddWebAPI).
// PIPELINE ORDER
//   ExceptionHandler -> Routing -> CORS -> AuthN -> TenantContext -> AuthZ
//   (the tenant is resolved AFTER authentication because it reads the JWT,
//    and BEFORE authorization because [HasPermission] checks need the
//    company's roles and subscriptions)
// =============================================================================
using Application;
using Application.Abstractions.Interfaces;
using WebAPI;
using WebAPI.Middleware;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// 1. Services ------------------------------------------------------------------
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddWebAPI(builder.Configuration);

// 2. Build ---------------------------------------------------------------------
WebApplication app = builder.Build();

// 3. Middleware pipeline ---------------------------------------------------------
// Exceptions -> RFC 7807 ProblemDetails (Middleware/GlobalExceptionHandler)
app.UseExceptionHandler();

app.UseRouting();
app.UseCors(WebApiDependencyInjection.CorsPolicyName);
app.UseAuthentication();
app.UseMiddleware<TenantContextMiddleware>();
app.UseAuthorization();

// Swagger UI in every environment except Production.
if (!app.Environment.IsProduction())
{
    app.MapOpenApi();
    IConfigurationSection swagger = builder.Configuration.GetSection("Swagger");
    app.UseSwagger(c => c.RouteTemplate = swagger["RouteTemplate"] ?? "swagger/{documentName}/swagger.json");
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint(swagger["EndpointUrl"] ?? "/swagger/v1/swagger.json", swagger["EndpointName"] ?? "API V1");
        c.RoutePrefix = swagger["RoutePrefix"] ?? "swagger";
    });
}

app.UseHttpsRedirection();

app.MapHealthChecks("/health");
app.MapControllers();

// 4. Maintenance commands (used by Makefile / CI) --------------------------------
//    dotnet run --project src/WebAPI -- migrate-all-tenants
if (args.Any(a => string.Equals(a, "migrate-all-tenants", StringComparison.OrdinalIgnoreCase)))
{
    using IServiceScope scope = app.Services.CreateScope();
    ITenantMigrationRunner migrator = scope.ServiceProvider.GetRequiredService<ITenantMigrationRunner>();
    await migrator.MigrateAllAsync(CancellationToken.None);
    return;
}

await app.RunAsync();
