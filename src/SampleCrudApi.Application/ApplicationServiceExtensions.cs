using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using SampleCrudApi.Application.Behaviors;

namespace SampleCrudApi.Application;

public static class ApplicationServiceExtensions
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(typeof(ApplicationServiceExtensions).Assembly);

            // Registration order determines pipeline wrapping:
            // LoggingBehavior (outermost) → ValidationBehavior → Handler
            cfg.AddOpenBehavior(typeof(LoggingBehavior<,>));
            cfg.AddOpenBehavior(typeof(ValidationBehavior<,>));
        });

        services.AddValidatorsFromAssembly(
            typeof(ApplicationServiceExtensions).Assembly,
            includeInternalTypes: true);

        return services;
    }
}
