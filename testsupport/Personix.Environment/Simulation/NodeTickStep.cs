using Microsoft.Extensions.DependencyInjection;
using Personix.Environment.Network;

namespace Personix.Environment.Simulation;

/// <summary>
/// The per-tick simulation step: on each tick, run every registered node's workers. This is the
/// minimal orchestration that connects the <see cref="SimulationClock"/> to node behaviour — the clock
/// ticks, this walks the network's nodes and lets each one's <see cref="INodeWorker"/> act. Delivery
/// latency (holding packets across ticks) layers on top later; this only drives the workers.
/// </summary>
internal sealed class NodeTickStep(SimulatedTorNetwork network) : ISimulationStep
{
    public async Task ExecuteAsync(TickContext tick, CancellationToken cancellationToken)
    {
        foreach (var host in network.Nodes)
        {
            foreach (var worker in host.Services.GetServices<INodeWorker>())
                await worker.OnTickAsync(tick, cancellationToken);
        }
    }
}
