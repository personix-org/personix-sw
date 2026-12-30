using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Personix.Domain.Models;
using Personix.Networking.Addressing;
using Personix.Networking.Serialization;
using Personix.Environment.Api;
using Personix.Environment.Enums;
using Personix.Mediator;

namespace Personix.Environment.Hosting;

/// <summary>
/// One simulated node: its address, current reachability, and its own composed service provider (the
/// production node core wired to the simulation's gateway client and API mediator). This type stands in for
/// Kestrel plus the inbound side of the real OnionGateway — everything that happens to a packet before the
/// node's own pipeline sees it. <see cref="State"/> is mutable so a test can take the node offline.
/// </summary>
internal sealed class SimulatedNodeHost(
    NodeAddressModel address, IServiceProvider services, NodeStateEnum state = NodeStateEnum.Online)
{
    public NodeAddressModel Address { get; } = address;

    public IServiceProvider Services { get; } = services;

    public NodeStateEnum State { get; set; } = state;

    /// <summary>
    /// The receive boundary: everything that must happen over the raw bytes, before anything is allowed to
    /// interpret them. Returns false for a dropped packet — a stranger's bad packet is an ordinary event
    /// here, never an exception.
    /// <para>
    /// The order is the point. Verify the signature over the bytes as they arrived, and only then parse
    /// them: the parser is attack surface, and running it on input from an unauthenticated sender is
    /// exactly the thing this ordering exists to prevent. It mirrors <c>NodeService</c> on the way out —
    /// serialize, then sign — read backwards.
    /// </para>
    /// </summary>
    public async Task<bool> ReceiveAsync(SerializedData data, CancellationToken cancellationToken)
    {
        // TODO(pipeline): this boundary belongs in WebApi.Common, called by both the production endpoint
        // and this host — right now only the simulation has one, so production would have to repeat it.
        // Also missing: the constant-size check (nothing pads yet, see NodeService).

        // 1. Is the outer From even an address, and did its key sign these exact bytes? Tor proves who we
        //    dialled, never who dialled us — this is the only thing that makes From more than a claim.
        if (!OnionAddress.VerifySignature(data.From, data.Payload, data.Signature))
            return false;

        // 2. Only now parse. The bytes are authenticated, so the parser is no longer running on input from
        //    an unknown sender.
        PacketEnvelopeOrNull(data, out var envelope);
        if (envelope is null)
            return false;

        // 3. The outer From picked the key, the inner one is what every step downstream will read and trust.
        //    If they disagree, someone is trying to be verified as one node and act as another.
        if (envelope.Head.From != data.From)
            return false;

        using var scope = Services.CreateScope();
        var apiMediator = scope.ServiceProvider
            .GetRequiredKeyedService<ISender>(SimulatedApiRegistration.ApiMediatorKey);
        var result = await apiMediator.Send(new ReceivePacketRequest(envelope), cancellationToken);
        return result.Handled;
    }

    private static void PacketEnvelopeOrNull(SerializedData data, out Networking.Packets.PacketEnvelope? envelope)
    {
        try
        {
            envelope = NodePacketSerializer.Deserialize(Encoding.UTF8.GetString(data.Payload));
        }
        catch (Exception)
        {
            // Malformed payload from a node that nonetheless signed it correctly — a bug on their side, or
            // a probe. Either way it is a dropped packet, not an exception that escapes into the host.
            envelope = null;
        }
    }
}
