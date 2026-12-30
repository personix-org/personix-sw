using System.Text;
using Personix.Application.Ports;
using Personix.Domain.Enums;
using Personix.Domain.Models;
using Personix.Infrastructure.Observability;
using Personix.Networking;
using Personix.Networking.Enums;
using Personix.Networking.Packets;
using Personix.Networking.Serialization;

namespace Personix.Infrastructure.Outbound;

/// <summary>
/// Infrastructure implementation of <see cref="INodeService"/>. Sits at the end of the outbound mediator
/// pipeline and turns an envelope into something that can cross a wire: it builds the packet — stamping
/// this node as the sender (<see cref="INodeIdentity"/>) so the return path can't be forged by business
/// code — serializes it, signs the resulting bytes, hands the opaque <see cref="SerializedData"/> to the
/// <see cref="IOnionGatewayClient"/>, and records the outbound metrics (<see cref="NodeMetrics"/>).
/// <para>
/// The order matters and is the mirror image of the receiving side: serialize, then sign the bytes. A
/// signature covers bytes, never an object graph, so it cannot be produced before there are bytes — and on
/// the far side it must be checked before those bytes are parsed back.
/// </para>
/// </summary>
internal sealed class NodeService(
    IOnionGatewayClient gateway, INodeIdentity identity, NodeMetrics metrics) : INodeService
{
    public async Task<NetworkDeliveryEnum> SendAsync(
        NodeAddressModel recipient, PacketBody? body, CancellationToken cancellationToken)
    {
        var packet = new PacketEnvelope
        {
            Head = new PacketHead
            {
                To = recipient,
                From = identity.Address,
                // TODO(routing): derive Method/Path from the request instead of hardcoding POST + inbound route
                Method = HttpMethodEnum.Post,
                Path = NodeRoutes.Inbound,
                TraceParent = ScaffoldTraceParent,
                // Declared only when there is content to declare — a Content-Type on a bodyless request
                // describes nothing, the same way HTTP omits it on a GET.
                ContentType = body is null ? null : ContentTypeEnum.Json,
            },
            Body = body,
        };

        var payload = Encoding.UTF8.GetBytes(NodePacketSerializer.Serialize(packet));

        // TODO(privacy): pad `payload` to a constant size here, before signing, so the signature covers the
        // padding too and nobody in the middle can reshape it. Needs two decisions first: the packet size,
        // and what happens to a payload that exceeds it (reject, or fragment — fragmentation is a
        // subsystem, not a line). Tor pads into fixed-size cells, but the CELL COUNT still leaks the volume,
        // so this is ours to do and not something the transport already handles.
        var data = new SerializedData
        {
            From = identity.Address,
            Signature = identity.Sign(payload),
            Payload = payload,
        };

        var outcome = await gateway.SendAsync(recipient, data, cancellationToken);
        metrics.RecordSent(outcome);
        return outcome;
    }

    // TODO(tracing): mint a real per-hop traceparent from Activity.Current — when the outbound tracing
    // behavior lands (see personix-sw-observability memory). Fixed scaffold value until then.
    private const string ScaffoldTraceParent = "00-00000000000000000000000000000001-0000000000000001-01";
}
