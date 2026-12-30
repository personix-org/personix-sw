using Personix.Domain.Enums;
using Personix.Domain.Models;
using Personix.Mediator;
using Personix.Networking.Packets;

namespace Personix.Application.Features.V1.Outbound;

/// <summary>
/// Request a business handler raises on the outbound mediator to send a message to another node. It is
/// not called directly — it goes through the outbound mediator so the pipeline (sign, seal to constant
/// size, traceparent — added later) runs over every send in one place; the terminal handler then hands
/// it to the node service, which builds and serializes the packet. Lives in Application so business code
/// can raise it without depending on Infrastructure; its handler lives in Infrastructure.
/// </summary>
/// <param name="Recipient">The node to send to.</param>
/// <param name="Body">The payload, or null for a request that does not use one (GET, DELETE).</param>
public sealed record SendToNodeRequest(NodeAddressModel Recipient, PacketBody? Body)
    : IRequest<NetworkDeliveryEnum>;
