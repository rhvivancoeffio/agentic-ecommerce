using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;
using Domain.Repositories;
using Application.Common.Interfaces;
using Infrastructure.Persistence;
using Infrastructure.Persistence.Repositories;
using Infrastructure.Vtex;
using Infrastructure.Messaging;

namespace Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Database
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var isDevelopment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") == "Development";
        
        services.AddDbContext<ApplicationDbContext>(options =>
        {
            options.UseNpgsql(connectionString);
            
            if (isDevelopment)
            {
                options.EnableSensitiveDataLogging(); // Logs parameter values (only for development)
                options.EnableDetailedErrors(); // More detailed error messages
            }
        });

            services.AddScoped<IProductRequestRepository, ProductRequestRepository>();
            services.AddScoped<ISellerRepository, SellerRepository>();

        // VTEX
        services.Configure<VtexOptions>(configuration.GetSection("Vtex"));
        services.AddHttpClient<IVtexCatalogService, VtexCatalogService>();
        services.AddSingleton<VtexOptions>(sp => 
            configuration.GetSection("Vtex").Get<VtexOptions>() ?? new VtexOptions());

        // RabbitMQ
        var rabbitMqConnectionString = configuration.GetConnectionString("RabbitMQ") 
            ?? "amqp://guest:guest@localhost:5672/";
        services.AddSingleton<IConnection>(sp =>
        {
            var factory = new ConnectionFactory
            {
                Uri = new Uri(rabbitMqConnectionString)
            };
            return factory.CreateConnection();
        });
        services.AddSingleton<IMessagePublisher, RabbitMQMessagePublisher>();

        return services;
    }
}
