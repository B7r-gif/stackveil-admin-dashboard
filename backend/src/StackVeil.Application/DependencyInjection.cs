using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace StackVeil.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;
        foreach (var validator in assembly.DefinedTypes
                     .Where(type => !type.IsAbstract && !type.IsInterface))
        {
            foreach (var serviceType in validator.ImplementedInterfaces.Where(type =>
                         type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IValidator<>)))
            {
                services.AddScoped(serviceType, validator.AsType());
            }
        }

        return services;
    }
}
