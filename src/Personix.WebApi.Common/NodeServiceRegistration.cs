using Microsoft.Extensions.DependencyInjection;
using Personix.Application;
using Personix.Infrastructure;

namespace Personix.WebApi.Common;

/// <summary>
/// Composes the layers into a running node — the shared core reused by both the real WebApi host and
/// the simulation. Registers the Application layer (business mediator, handlers) and the Infrastructure
/// layer (outbound mediator, ports). The gateway client (the outbound seam) and, in the simulation, the
/// API mediator are supplied by the host on top of this core.
/// </summary>
public static class NodeServiceRegistration
{
    public static IServiceCollection AddNodeCore(this IServiceCollection services)
    {
        services.AddApplicationLayer();
        services.AddInfrastructureLayer();
        return services;
    }
}
