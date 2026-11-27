// =============================================================================
// FILE    : RabbitMqConfiguration.cs
// LAYER   : Infrastructure -> Messaging
// PURPOSE : `AddRabbitMq()` - wires event-driven messaging:
//             - HST outbox processor (AddMultiTenantMessaging) that publishes
//               rows from Central + Tenant Outbox tables to RabbitMQ
//             - IOutboxStore / IDatabaseConnectionResolver / IOutboxPublisher
//             - MassTransit + RabbitMQ host, retry policy, enum-as-string JSON
//             - Receive endpoints (queue <- exchange + routing key -> consumer)
// WHY     : All broker topology for the service is visible in ONE file.
// SWITCHES: "OutboxProcessor:Enabled" and "RabbitMQ:Enabled" let you run the
//           API locally / in tests without a broker.
// ADD A CONSUMER: create the consumer class, then add a ReceiveEndpoint below.
//   Queue naming:  <event>-<central|tenant>-template-service-queue
// =============================================================================
using System.Text.Json.Serialization;
using Application.Abstractions.Interfaces;
using HST.Common.Messaging.Abstractions;
using HST.Common.Messaging.DependencyInjection;
using HST.Common.Messaging.Models;
using Infrastructure.Central.External.Tenant;
using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Infrastructure.Messaging;

public static class RabbitMqConfiguration
{
    private const string IdentityCentralExchange = "central-identity-service-exchange";

    public static IServiceCollection AddRabbitMq(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Outbox (HST.Shared.Messaging)
        if (configuration.GetValue<bool?>("OutboxProcessor:Enabled") ?? true)
        {
            services.AddMultiTenantMessaging();
        }

        services.AddScoped<IOutboxStore, OutboxStore>();
        services.AddScoped<IDatabaseConnectionResolver, DatabaseConnectionResolver>();
        services.AddScoped<IOutboxPublisher, OutboxPublisher>();
        services.Configure<OutboxProcessorOptions>(configuration.GetSection("OutboxProcessor"));

        // Allow disabling RabbitMQ (local development without a broker, tests)
        if (!(configuration.GetValue<bool?>("RabbitMQ:Enabled") ?? true))
        {
            return services;
        }

        services.AddMassTransit(x =>
        {
            // Registers every IConsumer<T> in this assembly
            x.AddConsumers(typeof(RabbitMqConfiguration).Assembly);

            x.UsingRabbitMq((context, cfg) =>
            {
                IConfigurationSection rabbit = configuration.GetSection("RabbitMQ");
                string host = rabbit["Host"] ?? "localhost";
                int port = rabbit.GetValue<int?>("Port") ?? 5672;
                string virtualHost = rabbit["VirtualHost"] ?? "/";

                cfg.Host(
                    new Uri($"rabbitmq://{host}:{port}{virtualHost}"),
                    h =>
                    {
                        h.Username(rabbit["Username"] ?? string.Empty);
                        h.Password(rabbit["Password"] ?? string.Empty);
                    });

                // Retry failed messages 5 times, 10 seconds apart
                cfg.UseMessageRetry(r => r.Interval(5, TimeSpan.FromSeconds(10)));

                cfg.ConfigureJsonSerializerOptions(options =>
                {
                    options.Converters.Add(new JsonStringEnumConverter());
                    return options;
                });

                // ---- Consumers ------------------------------------------------
                cfg.ReceiveEndpoint("tenant-created-central-template-service-queue", e =>
                {
                    e.ConfigureConsumeTopology = false;
                    e.Bind(IdentityCentralExchange, b =>
                    {
                        b.ExchangeType = "topic";
                        b.RoutingKey = "identity.tenant.created";
                    });
                    e.ConfigureConsumer<CreateTenantConsumer>(context);
                });
            });
        });

        return services;
    }
}
