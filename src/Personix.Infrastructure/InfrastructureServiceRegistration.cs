using Microsoft.Extensions.DependencyInjection;
using Personix.Application.Ports;
using Personix.Infrastructure.Behaviors;
using Personix.Infrastructure.Observability;
using Personix.Infrastructure.Outbound;
using Personix.Mediator;

namespace Personix.Infrastructure;

/// <summary>
/// Composition entry point for the Infrastructure layer. Registers the outbound mediator as a keyed
/// <see cref="ISender"/> under <see cref="OutboundMediatorKey"/> (its own pipeline, separate from the
/// Application mediator) and wires the <see cref="INodeService"/> port to its implementation. The
/// gateway client (<see cref="IOnionGatewayClient"/>) is supplied by the host — the real OnionGateway
/// in production, the in-memory network in the simulation.
/// </summary>
public static class InfrastructureServiceRegistration
{
    /// <summary>
    /// DI key of the outbound mediator — the one that ships a message to another node. Lives here, at
    /// its registration. Injected by hosting/worker code (Infrastructure and above, e.g. a background
    /// worker); Application business code stays behind the port and never resolves it directly.
    /// </summary>
    public const string OutboundMediatorKey = "outbound";

    public static IServiceCollection AddInfrastructureLayer(this IServiceCollection services)
    {
        services.AddMetrics();
        services.AddMediator(
            OutboundMediatorKey,
            configure => configure
                .RegisterServicesFromAssembly(typeof(AssemblyMarker).Assembly)
                .AddBehavior(typeof(OutboundPipelineBehavior<,>)));
        services.AddScoped<INodeService, NodeService>();
        services.AddSingleton<NodeMetrics>();
        return services;
    }
}
