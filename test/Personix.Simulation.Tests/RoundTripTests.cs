using Microsoft.Extensions.DependencyInjection;
using Personix.Application.Features.V1.Outbound;
using Personix.Application.Features.V1.Ping;
using Personix.Application.Identity;
using Personix.Application.Ports;
using Personix.Domain.Enums;
using Personix.Domain.Models;
using Personix.Environment.Api;
using Personix.Environment.Hosting;
using Personix.Environment.Network;
using Personix.Environment.Simulation;
using Personix.Infrastructure;
using Personix.Mediator;
using Personix.Networking.Addressing;
using Personix.Networking.Packets;
using Personix.WebApi.Common;

namespace Personix.Simulation.Tests;

/// <summary>
/// Round trip across the stack: A sends a request to B, B handles it and — on the next tick — sends a
/// reply back to A, which A receives. The reply is a separate packet in the opposite direction (uzel =
/// klient i server), not a synchronous return. The responder's behaviour (store the request, reply on
/// tick) is a test-only scenario registered into its container — production code stays untouched.
/// </summary>
public sealed class RoundTripTests
{
    [Fact]
    public async Task RequestToResponder_ComesBackAsAReply_OnTheNextTick()
    {
        var network = new SimulatedTorNetwork();
        var nodeA = CreateNode(NodeKeyPair.Generate(), network);
        var nodeB = CreateResponderNode(NodeKeyPair.Generate(), network);
        network.Register(nodeA);
        network.Register(nodeB);
        var clock = new SimulationClock(new NodeTickStep(network), new Version7TickIdSource());

        // A sends "ping" to B. B receives and stores it, but does NOT reply synchronously.
        var sent = await SendAsync(nodeA, nodeB.Address, "ping");

        sent.ShouldBe(NetworkDeliveryEnum.Delivered);
        nodeA.Services.GetRequiredService<NodeInbox>().Handled.ShouldBeEmpty();          // no reply yet
        nodeB.Services.GetRequiredService<PendingRequest>().Value.ShouldNotBeNull();     // B is holding it

        // Next tick: B's worker sends the reply back to A, and A receives it.
        await clock.AdvanceAsync();

        nodeA.Services.GetRequiredService<NodeInbox>().Handled.ShouldBe(["pong:ping"]);
        nodeB.Services.GetRequiredService<PendingRequest>().Value.ShouldBeNull();        // B is done
    }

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
            .AddNodeCore()
            .AddSimulatedApiLayer()
            .AddSingleton<INodeIdentity>(new NodeIdentity(keyPair))
            .AddSingleton<IOnionGatewayClient>(new SimulatedOnionGatewayClient(network))
            .BuildServiceProvider();
        return new SimulatedNodeHost(keyPair.Address, services);
    }

    // Responder = base node + a test-only scenario: a business handler that stores the request, and a
    // worker that on the next tick replies. This is the "scénářová část nodu" — test-only, not production.
    private static SimulatedNodeHost CreateResponderNode(NodeKeyPair keyPair, SimulatedTorNetwork network)
    {
        var services = new ServiceCollection()
            .AddNodeCore()
            .AddSimulatedApiLayer()
            .AddSingleton<INodeIdentity>(new NodeIdentity(keyPair))
            .AddSingleton<IOnionGatewayClient>(new SimulatedOnionGatewayClient(network))
            .AddSingleton<PendingRequest>()
            .AddTransient<IRequestHandler<PingRequest, PingResponse>, StoringBusinessHandler>() // overrides default
            .AddSingleton<INodeWorker, ReplyWorker>()
            .BuildServiceProvider();
        return new SimulatedNodeHost(keyPair.Address, services);
    }
}

/// <summary>Test-only: what the responder is currently holding to reply to (its scenario state).</summary>
internal sealed class PendingRequest
{
    public (NodeAddressModel Sender, string Message)? Value { get; set; }
}

/// <summary>Test-only business handler: instead of echoing, it stores who asked and what, for the worker.</summary>
internal sealed class StoringBusinessHandler(PendingRequest pending) : IRequestHandler<PingRequest, PingResponse>
{
    public Task<PingResponse> Handle(PingRequest request, CancellationToken cancellationToken)
    {
        if (request.Sender is not null)
            pending.Value = (request.Sender, request.Message);
        return Task.FromResult(new PingResponse(request.Message));
    }
}

/// <summary>Test-only worker: on a tick, if there is a pending request, reply to its sender and clear it.</summary>
internal sealed class ReplyWorker(
    PendingRequest pending,
    [FromKeyedServices(InfrastructureServiceRegistration.OutboundMediatorKey)] ISender outbound) : INodeWorker
{
    public async Task OnTickAsync(TickContext tick, CancellationToken cancellationToken)
    {
        if (pending.Value is not { } request)
            return;

        pending.Value = null;
        await outbound.Send(
            new SendToNodeRequest(request.Sender, new PacketBody { Content = Encoding.UTF8.GetBytes($"pong:{request.Message}") }),
            cancellationToken);
    }
}
