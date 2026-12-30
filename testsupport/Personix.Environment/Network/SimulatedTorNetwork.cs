using Personix.Domain.Enums;
using Personix.Domain.Models;
using Personix.Environment.Enums;
using Personix.Environment.Hosting;
using Personix.Networking.Serialization;

namespace Personix.Environment.Network;

/// <summary>
/// The in-memory stand-in for the Tor network the simulated nodes talk over — the central object that
/// replaces the real internet / Tor. Holds the registry of nodes by address (the slovník) and delivers
/// an opaque payload to the recipient, returning the transport-level outcome from the recipient's
/// presence and state, exactly as a real network would: no such node →
/// <see cref="NetworkDeliveryEnum.Unreachable"/>, node offline → <see cref="NetworkDeliveryEnum.Offline"/>,
/// otherwise → <see cref="NetworkDeliveryEnum.Delivered"/>. It routes by recipient address alone — the
/// sender is sealed inside the payload, invisible here just as it is to Tor. Latency, tick scheduling
/// and cover traffic layer on top later (the network decides <em>when</em>, the node decides cover —
/// kept separate on purpose).
/// </summary>
internal sealed class SimulatedTorNetwork
{
    private readonly Dictionary<string, SimulatedNodeHost> _nodes = new();

    /// <summary>All registered nodes — the tick orchestration walks these to run their workers.</summary>
    public IEnumerable<SimulatedNodeHost> Nodes => _nodes.Values;

    public void Register(SimulatedNodeHost host) => _nodes[host.Address.Address] = host;

    /// <summary>
    /// Deliver an opaque <paramref name="payload"/> to <paramref name="recipient"/>, returning the
    /// network-level outcome. The network — not a per-node transport — decides it from the registry.
    /// <para>
    /// <see cref="NetworkDeliveryEnum.Delivered"/> means the bytes arrived, nothing more. The recipient may
    /// well drop them a microsecond later for a bad signature, and the sender will never learn that: the
    /// transport reports transport outcomes, and Tor is no more forthcoming.
    /// </para>
    /// </summary>
    public async Task<NetworkDeliveryEnum> DeliverAsync(
        NodeAddressModel recipient, SerializedData payload, CancellationToken cancellationToken)
    {
        if (!_nodes.TryGetValue(recipient.Address, out var host))
            return NetworkDeliveryEnum.Unreachable;

        if (host.State != NodeStateEnum.Online)
            return NetworkDeliveryEnum.Offline;

        await host.ReceiveAsync(payload, cancellationToken);
        return NetworkDeliveryEnum.Delivered;
    }
}
