using Personix.Mediator;
using Personix.Networking.Packets;

namespace Personix.Environment.Api;

/// <summary>
/// The API mediator's request: one inbound packet just arrived at this node. This mediator stands in
/// for the WebApi middleware in the simulation — its pipeline (tracing, authn, routing, cover guard —
/// added later) runs here before the packet is dispatched into the Application layer.
/// </summary>
internal sealed record ReceivePacketRequest(PacketEnvelope Envelope) : IRequest<ReceivePacketResult>;
