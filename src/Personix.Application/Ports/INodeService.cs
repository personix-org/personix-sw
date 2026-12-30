using Personix.Domain.Enums;
using Personix.Domain.Models;
using Personix.Networking.Packets;

namespace Personix.Application.Ports;

/// <summary>
/// Sends a message to another node. Sits behind the outbound mediator (its terminal step calls this)
/// and in front of the gateway client. Given the recipient and the packet body, it builds the packet
/// (stamping this node as the sender via <see cref="INodeIdentity"/>) and serializes it, then hands the
/// opaque payload to the gateway client. Returns the transport-level outcome, not the application reply.
/// </summary>
public interface INodeService
{
    /// <param name="body">The payload, or null for a request that does not use one (GET, DELETE).</param>
    Task<NetworkDeliveryEnum> SendAsync(NodeAddressModel recipient, PacketBody? body, CancellationToken cancellationToken);
}
