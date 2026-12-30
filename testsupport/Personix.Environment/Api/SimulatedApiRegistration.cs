using Microsoft.Extensions.DependencyInjection;
using Personix.Mediator;

namespace Personix.Environment.Api;

/// <summary>
/// Registers the simulation's API mediator as a keyed <see cref="ISender"/> under
/// <see cref="ApiMediatorKey"/> — the inbound entry point that stands in for the WebApi middleware —
/// plus the node's <see cref="NodeInbox"/> observability record. Layered on top of the node core
/// (<c>AddNodeCore</c>) when a simulated node is composed.
/// </summary>
internal static class SimulatedApiRegistration
{
    /// <summary>
    /// DI key of the API mediator — the simulation's inbound WebApi-middleware stand-in. <c>internal</c>:
    /// it is injected only from within this (Environment) assembly (<see cref="Hosting.SimulatedNodeHost"/>),
    /// so it needs no wider reach.
    /// </summary>
    internal const string ApiMediatorKey = "api";

    public static IServiceCollection AddSimulatedApiLayer(this IServiceCollection services)
    {
        services.AddSingleton<NodeInbox>();
        services.AddMediator(
            ApiMediatorKey,
            configure => configure
                .RegisterServicesFromAssembly(typeof(SimulatedApiRegistration).Assembly)
                .AddBehavior(typeof(ApiPipelineBehavior<,>)));
        return services;
    }
}
