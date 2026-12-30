using Microsoft.Extensions.DependencyInjection;
using Personix.Application.Behaviors;
using Personix.Mediator;

namespace Personix.Application;

/// <summary>
/// Composition entry point for the Application layer. Registers the business mediator as a keyed
/// <see cref="ISender"/> under <see cref="MediatorKey"/>, scanning this assembly for request handlers.
/// Keyed (not the default sender) so it coexists with the other mediators in the system — the API
/// mediator (simulation) and the outbound mediator (Infrastructure) — each with its own pipeline.
/// Business pipeline behaviors (validation, idempotence, …) get added here as they arrive.
/// </summary>
public static class ApplicationServiceRegistration
{
    /// <summary>DI key of the Application-layer mediator — the one that handles business actions.</summary>
    public const string MediatorKey = "application";

    public static IServiceCollection AddApplicationLayer(this IServiceCollection services)
    {
        services.AddMediator(
            MediatorKey,
            configure => configure
                .RegisterServicesFromAssembly(typeof(AssemblyMarker).Assembly)
                .AddBehavior(typeof(ApplicationPipelineBehavior<,>)));
        return services;
    }
}
