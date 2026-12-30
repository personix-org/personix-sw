using Personix.Domain.Enums;
using Personix.Domain.Models;
using Personix.Networking.Serialization;

namespace Personix.Application.Ports;

/// <summary>
/// Client of the local OnionGateway — the seam that carries a packet to another node. A port: the
/// caller (the node service) only ever sees this abstraction, never Tor. In production it is generated
/// by NSwag against the gateway's REST API and the gateway pushes the packet through Tor (SOCKS5) to the
/// recipient's <c>.onion</c>; in the simulation a fake drops the packet straight into the in-memory
/// <see cref="NodeAddressModel"/>-keyed network. Lives in Application.Ports so both implementations —
/// the production client (Infrastructure) and the fake (the test environment) — depend on it downward.
/// <para>
/// It takes a <see cref="SerializedData"/>, not an envelope: by this point the packet is signed bytes, and
/// the gateway is not supposed to understand them. Both implementations only carry it — one over Tor, one
/// across a dictionary — and neither reads inside. That is the same contract Tor itself offers.
/// </para>
/// </summary>
public interface IOnionGatewayClient
{
    Task<NetworkDeliveryEnum> SendAsync(
        NodeAddressModel recipient, SerializedData payload, CancellationToken cancellationToken);
}
