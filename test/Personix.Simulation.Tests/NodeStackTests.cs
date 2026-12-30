using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Personix.Application.Features.V1.Outbound;
using Personix.Application.Identity;
using Personix.Application.Ports;
using Personix.Domain.Enums;
using Personix.Domain.Models;
using Personix.Environment.Api;
using Personix.Environment.Enums;
using Personix.Environment.Hosting;
using Personix.Environment.Network;
using Personix.Infrastructure;
using Personix.Mediator;
using Personix.Networking.Addressing;
using Personix.Networking.Packets;
using Personix.WebApi.Common;

namespace Personix.Simulation.Tests;

/// <summary>
/// End-to-end across the whole constructed stack. Node A sends to node B by raising
/// <see cref="SendToNodeRequest"/> on its outbound mediator; the pipeline runs, the node service builds
/// and serializes the packet, signs the bytes, hands it to the gateway client, the in-memory Tor network
/// delivers the opaque payload, and node B verifies the signature, deserializes, and handles it through its
/// API mediator → Application mediator → business handler. The network's answer (Delivered / Unreachable /
/// Offline) comes from the recipient's presence and state.
/// <para>
/// Every node here is generated from a real ed25519 key pair, so its address is a real 56-character
/// <c>.onion</c> derived from that key — the same self-certifying identity a production node has. That is
/// what lets the signature check on the receiving side be the same code in both worlds.
/// </para>
/// </summary>
public sealed class NodeStackTests
{
    [Fact]
    public async Task Message_FromNodeA_IsHandledByNodeB_ThroughTheFullStack()
    {
        var network = new SimulatedTorNetwork();
        var nodeA = CreateNode(NodeKeyPair.Generate(), network);
        var nodeB = CreateNode(NodeKeyPair.Generate(), network);
        network.Register(nodeA);
        network.Register(nodeB);

        var result = await SendAsync(nodeA, nodeB.Address, "hello-from-a");

        result.ShouldBe(NetworkDeliveryEnum.Delivered);
        nodeB.Services.GetRequiredService<NodeInbox>().Handled.ShouldBe(["hello-from-a"]);
        nodeA.Services.GetRequiredService<NodeInbox>().Handled.ShouldBeEmpty();
    }

    [Fact]
    public async Task Message_ToUnknownNode_IsUnreachable()
    {
        var network = new SimulatedTorNetwork();
        var nodeA = CreateNode(NodeKeyPair.Generate(), network);
        network.Register(nodeA);

        // A well-formed address of a node that simply is not here — nobody ever registered this key.
        var result = await SendAsync(nodeA, NodeKeyPair.Generate().Address, "x");

        result.ShouldBe(NetworkDeliveryEnum.Unreachable);
    }

    [Fact]
    public async Task Message_ToOfflineNode_IsOffline_AndNotHandled()
    {
        var network = new SimulatedTorNetwork();
        var nodeA = CreateNode(NodeKeyPair.Generate(), network);
        var nodeB = CreateNode(NodeKeyPair.Generate(), network);
        nodeB.State = NodeStateEnum.Offline;
        network.Register(nodeA);
        network.Register(nodeB);

        var result = await SendAsync(nodeA, nodeB.Address, "x");

        result.ShouldBe(NetworkDeliveryEnum.Offline);
        nodeB.Services.GetRequiredService<NodeInbox>().Handled.ShouldBeEmpty();
    }

    [Fact]
    public async Task EveryNodeAnswersOnARealOnionAddress_DerivedFromItsKey()
    {
        var node = CreateNode(NodeKeyPair.Generate(), new SimulatedTorNetwork());

        // Not decoration: the recipient recovers the sender's public key from this string alone, so an
        // address that was not derived from a key would make signature verification impossible.
        OnionAddress.IsValid(node.Address).ShouldBeTrue();
        node.Address.Address.Length.ShouldBe(OnionAddress.AddressLength + ".onion".Length);
    }

    // A node sends by raising the request on its own outbound mediator — the production entry point.
    private static async Task<NetworkDeliveryEnum> SendAsync(
        SimulatedNodeHost from, NodeAddressModel to, string message)
    {
        using var scope = from.Services.CreateScope();
        var outbound = scope.ServiceProvider.GetRequiredKeyedService<ISender>(InfrastructureServiceRegistration.OutboundMediatorKey);
        return await outbound.Send(new SendToNodeRequest(to, new PacketBody { Content = Encoding.UTF8.GetBytes(message) }));
    }

    private static SimulatedNodeHost CreateNode(NodeKeyPair keyPair, SimulatedTorNetwork network)
    {
        var services = new ServiceCollection()
            .AddNodeCore()                                                     // production core: App + Infra
            .AddSimulatedApiLayer()                                            // simulation: API mediator + inbox
            .AddSingleton<INodeIdentity>(new NodeIdentity(keyPair))
            .AddSingleton<IOnionGatewayClient>(new SimulatedOnionGatewayClient(network))
            .BuildServiceProvider();
        return new SimulatedNodeHost(keyPair.Address, services);
    }
}
