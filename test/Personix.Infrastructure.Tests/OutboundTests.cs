using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Personix.Application.Features.V1.Outbound;
using Personix.Application.Identity;
using Personix.Application.Ports;
using Personix.Domain.Enums;
using Personix.Domain.Models;
using Personix.Mediator;
using Personix.Networking.Addressing;
using Personix.Networking.Packets;
using Personix.Networking.Serialization;

namespace Personix.Infrastructure.Tests;

/// <summary>
/// The outbound path: a business handler raises <see cref="SendToNodeRequest"/> on the keyed outbound
/// mediator; its pipeline runs, the terminal handler calls the node service, which builds the packet
/// (stamping this node as the sender), serializes it, signs the bytes, and hands the opaque
/// <see cref="SerializedData"/> to the <see cref="IOnionGatewayClient"/>. The caller sees only the mediator
/// and the network outcome — never the gateway or Tor.
/// </summary>
public sealed class OutboundTests
{
    [Fact]
    public async Task SendToNodeRequest_BuildsSerializesAndSignsThePacket_ToTheGatewayClient()
    {
        var self = NodeKeyPair.Generate();
        var peer = NodeKeyPair.Generate();
        SerializedData? captured = null;
        var gateway = new Mock<IOnionGatewayClient>();
        gateway
            .Setup(g => g.SendAsync(It.IsAny<NodeAddressModel>(), It.IsAny<SerializedData>(), It.IsAny<CancellationToken>()))
            .Callback<NodeAddressModel, SerializedData, CancellationToken>((_, data, _) => captured = data)
            .ReturnsAsync(NetworkDeliveryEnum.Delivered);
        var provider = new ServiceCollection()
            .AddSingleton(gateway.Object)
            .AddSingleton<INodeIdentity>(new NodeIdentity(self))
            .AddInfrastructureLayer()
            .BuildServiceProvider();
        var outbound = provider.GetRequiredKeyedService<ISender>(InfrastructureServiceRegistration.OutboundMediatorKey);

        var result = await outbound.Send(
            new SendToNodeRequest(peer.Address, new PacketBody { Content = Encoding.UTF8.GetBytes("hello") }));

        result.ShouldBe(NetworkDeliveryEnum.Delivered);
        gateway.Verify(
            g => g.SendAsync(
                It.Is<NodeAddressModel>(address => address == peer.Address),
                It.IsAny<SerializedData>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        // The node service built the packet: our identity as the sender, the recipient, and the body — all
        // serialized into the opaque payload the gateway received.
        captured.ShouldNotBeNull();
        var packet = NodePacketSerializer.Deserialize(Encoding.UTF8.GetString(captured.Payload));
        packet.Head.To.ShouldBe(peer.Address);
        packet.Head.From.ShouldBe(self.Address);
        packet.Body.ShouldNotBeNull();
        Encoding.UTF8.GetString(packet.Body.Content).ShouldBe("hello");
    }

    [Fact]
    public async Task TheSignatureItSends_VerifiesAgainstThisNodesAddress()
    {
        var self = NodeKeyPair.Generate();
        SerializedData? captured = null;
        var gateway = new Mock<IOnionGatewayClient>();
        gateway
            .Setup(g => g.SendAsync(It.IsAny<NodeAddressModel>(), It.IsAny<SerializedData>(), It.IsAny<CancellationToken>()))
            .Callback<NodeAddressModel, SerializedData, CancellationToken>((_, data, _) => captured = data)
            .ReturnsAsync(NetworkDeliveryEnum.Delivered);
        var provider = new ServiceCollection()
            .AddSingleton(gateway.Object)
            .AddSingleton<INodeIdentity>(new NodeIdentity(self))
            .AddInfrastructureLayer()
            .BuildServiceProvider();
        var outbound = provider.GetRequiredKeyedService<ISender>(InfrastructureServiceRegistration.OutboundMediatorKey);

        await outbound.Send(
            new SendToNodeRequest(NodeKeyPair.Generate().Address, new PacketBody { Content = [1, 2, 3] }));

        // What the recipient will do, and the whole reason the signature exists: prove the From on this
        // packet is not just a claim. The outer From is only a pointer to the key — the signature is what
        // makes it true.
        captured.ShouldNotBeNull();
        captured.From.ShouldBe(self.Address);
        OnionAddress.VerifySignature(captured.From, captured.Payload, captured.Signature).ShouldBeTrue();
    }
}
