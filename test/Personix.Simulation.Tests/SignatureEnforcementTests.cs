using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Personix.Application.Identity;
using Personix.Application.Ports;
using Personix.Domain.Enums;
using Personix.Domain.Models;
using Personix.Environment.Api;
using Personix.Environment.Hosting;
using Personix.Environment.Network;
using Personix.Networking;
using Personix.Networking.Addressing;
using Personix.Networking.Enums;
using Personix.Networking.Packets;
using Personix.Networking.Serialization;
using Personix.WebApi.Common;

namespace Personix.Simulation.Tests;

/// <summary>
/// The attack the whole signing layer exists to stop. Tor authenticates the node you dial, never the node
/// dialling you, so nothing at the transport level prevents an attacker from writing someone else's address
/// into <c>From</c> — in a reputation system that would mean anyone can say anything about anyone as anyone.
/// <para>
/// These tests bypass the outbound mediator on purpose. A well-behaved node stamps its own identity into
/// every packet, so the only way to forge one is to hand-build it and push it into the network, which is
/// exactly what an attacker with their own client would do.
/// </para>
/// </summary>
public sealed class SignatureEnforcementTests
{
    [Fact]
    public async Task PacketClaimingSomeoneElsesAddress_IsDropped()
    {
        var network = new SimulatedTorNetwork();
        var victim = NodeKeyPair.Generate();
        var receiver = CreateNode(NodeKeyPair.Generate(), network);
        network.Register(receiver);
        var attacker = NodeKeyPair.Generate();

        // The forgery: a packet that says it is from the victim, signed with the attacker's key — which is
        // the only key they have. The claim is free, the signature is not.
        var forged = BuildPacket(from: victim.Address, to: receiver.Address, signWith: attacker, "trust me");

        var delivered = await network.DeliverAsync(receiver.Address, forged, CancellationToken.None);

        // The transport still says Delivered: bytes arrived, and Tor would say the same. What matters is
        // that nothing above the receive boundary ever saw them.
        delivered.ShouldBe(NetworkDeliveryEnum.Delivered);
        receiver.Services.GetRequiredService<NodeInbox>().Handled.ShouldBeEmpty();
    }

    [Fact]
    public async Task PacketSignedWithItsOwnKey_IsHandled()
    {
        var network = new SimulatedTorNetwork();
        var receiver = CreateNode(NodeKeyPair.Generate(), network);
        network.Register(receiver);
        var sender = NodeKeyPair.Generate();

        // The control case: same hand-built path, but the sender signs as itself. If this did not pass, the
        // test above would prove nothing — everything would be dropped for some unrelated reason.
        var honest = BuildPacket(from: sender.Address, to: receiver.Address, signWith: sender, "hello");

        await network.DeliverAsync(receiver.Address, honest, CancellationToken.None);

        receiver.Services.GetRequiredService<NodeInbox>().Handled.ShouldBe(["hello"]);
    }

    [Fact]
    public async Task PacketWhoseInnerFromContradictsTheOuterOne_IsDropped()
    {
        var network = new SimulatedTorNetwork();
        var receiver = CreateNode(NodeKeyPair.Generate(), network);
        network.Register(receiver);
        var attacker = NodeKeyPair.Generate();
        var victim = NodeKeyPair.Generate();

        // Subtler: the signature is genuine and verifies against the OUTER From, so step one passes. But the
        // envelope inside — the one every step downstream actually reads — claims to be the victim. Without
        // the inner/outer cross-check, the attacker would be verified as themselves and act as someone else.
        var envelope = Envelope(from: victim.Address, to: receiver.Address, "trust me");
        var payload = Encoding.UTF8.GetBytes(NodePacketSerializer.Serialize(envelope));
        var mismatched = new SerializedData
        {
            From = attacker.Address,
            Signature = attacker.Sign(payload),
            Payload = payload,
        };

        await network.DeliverAsync(receiver.Address, mismatched, CancellationToken.None);

        receiver.Services.GetRequiredService<NodeInbox>().Handled.ShouldBeEmpty();
    }

    [Fact]
    public async Task PacketAlteredAfterSigning_IsDropped()
    {
        var network = new SimulatedTorNetwork();
        var receiver = CreateNode(NodeKeyPair.Generate(), network);
        network.Register(receiver);
        var sender = NodeKeyPair.Generate();

        var honest = BuildPacket(from: sender.Address, to: receiver.Address, signWith: sender, "hello");
        var tampered = honest with { Payload = honest.Payload.ToArray() };
        tampered.Payload[^1] ^= 0xFF;   // a byte flipped in flight

        await network.DeliverAsync(receiver.Address, tampered, CancellationToken.None);

        receiver.Services.GetRequiredService<NodeInbox>().Handled.ShouldBeEmpty();
    }

    private static SerializedData BuildPacket(
        NodeAddressModel from, NodeAddressModel to, NodeKeyPair signWith, string message)
    {
        var payload = Encoding.UTF8.GetBytes(NodePacketSerializer.Serialize(Envelope(from, to, message)));
        return new SerializedData { From = from, Signature = signWith.Sign(payload), Payload = payload };
    }

    private static PacketEnvelope Envelope(NodeAddressModel from, NodeAddressModel to, string message) => new()
    {
        Head = new PacketHead
        {
            To = to,
            From = from,
            Method = HttpMethodEnum.Post,
            Path = NodeRoutes.Inbound,
            TraceParent = "00-00000000000000000000000000000001-0000000000000001-01",
            ContentType = ContentTypeEnum.Json,
        },
        Body = new PacketBody { Content = Encoding.UTF8.GetBytes(message) },
    };

    private static SimulatedNodeHost CreateNode(NodeKeyPair keyPair, SimulatedTorNetwork network)
    {
        var services = new ServiceCollection()
            .AddNodeCore()
            .AddSimulatedApiLayer()
            .AddSingleton<INodeIdentity>(new NodeIdentity(keyPair))
            .AddSingleton<IOnionGatewayClient>(new SimulatedOnionGatewayClient(network))
            .BuildServiceProvider();
        return new SimulatedNodeHost(keyPair.Address, services);
    }
}
