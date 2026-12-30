using Personix.Application.Ports;
using Personix.Domain.Enums;
using Personix.Domain.Models;
using Personix.Networking.Serialization;

namespace Personix.Environment.Network;

/// <summary>
/// The simulation's <see cref="IOnionGatewayClient"/> — the seam that replaces the real OnionGateway
/// (and Tor). Instead of pushing the opaque payload through Tor to a <c>.onion</c>, it drops it straight
/// into the central <see cref="SimulatedTorNetwork"/>. It neither knows nor adds the sender — the sender
/// rides inside the (opaque) payload, invisible to the transport, exactly as it is over Tor. The node
/// service is oblivious: it uses the same port in production and in the simulation.
/// <para>
/// It does not encrypt, and that is not a shortcut. Over Tor the transport encrypts for us — a real node
/// hands the gateway a plaintext payload too, and every <c>.onion</c> site speaks plain HTTP into it. What
/// makes the payload opaque to everything downstream is that it is already bytes, and that part the
/// simulation does for real.
/// </para>
/// </summary>
internal sealed class SimulatedOnionGatewayClient(SimulatedTorNetwork network) : IOnionGatewayClient
{
    public Task<NetworkDeliveryEnum> SendAsync(
        NodeAddressModel recipient, SerializedData payload, CancellationToken cancellationToken)
        => network.DeliverAsync(recipient, payload, cancellationToken);
}
