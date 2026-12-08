using Decenea.Application.Abstractions.Messaging;
using Microsoft.Extensions.DependencyInjection;

namespace Decenea.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        AddDomainEventHandlers(services);
        return services;
    }

    private static void AddDomainEventHandlers(IServiceCollection services)
    {
        var registrations = typeof(DependencyInjection).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false })
            .SelectMany(type => type.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IDomainEventHandler<>))
                .Select(contract => (contract, type)));

        foreach (var (contract, implementation) in registrations)
            services.AddScoped(contract, implementation);
    }
}
