using System.Diagnostics.Metrics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Moq;
using Personix.Application.Features.V1.Outbound;
using Personix.Application.Identity;
using Personix.Application.Ports;
using Personix.Domain.Enums;
using Personix.Domain.Models;
using Personix.Infrastructure.Observability;
using Personix.Mediator;
using Personix.Networking.Addressing;
using Personix.Networking.Packets;
using Personix.Networking.Serialization;

namespace Personix.Infrastructure.Tests;

/// <summary>
/// Sending a packet records the production metrics: one <c>packets-sent.count</c> and one
/// <c>delivery-outcome.count</c> tagged with the transport outcome. Metrics are read through an isolated
/// per-container meter (<see cref="IMeterFactory"/>), so this exercises the real instruments the node
/// emits — no global shared meter, no cross-test leakage.
/// </summary>
public sealed class NodeMetricsTests
{
    [Fact]
    public async Task Send_RecordsSentPacketAndOutcome()
    {
        var gateway = new Mock<IOnionGatewayClient>();
        gateway
            .Setup(g => g.SendAsync(It.IsAny<NodeAddressModel>(), It.IsAny<SerializedData>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(NetworkDeliveryEnum.Delivered);
        var provider = new ServiceCollection()
            .AddSingleton(gateway.Object)
            .AddSingleton<INodeIdentity>(new NodeIdentity(NodeKeyPair.Generate()))
            .AddInfrastructureLayer()
            .BuildServiceProvider();
        var meterFactory = provider.GetRequiredService<IMeterFactory>();
        using var sent = new MetricCollector<long>(meterFactory, NodeMetrics.MeterName, "packets-sent.count");
        using var outcome = new MetricCollector<long>(meterFactory, NodeMetrics.MeterName, "delivery-outcome.count");
        var mediator = provider.GetRequiredKeyedService<ISender>(InfrastructureServiceRegistration.OutboundMediatorKey);

        await mediator.Send(
            new SendToNodeRequest(NodeKeyPair.Generate().Address, new PacketBody { Content = Encoding.UTF8.GetBytes("hello") }));

        sent.GetMeasurementSnapshot().ShouldHaveSingleItem().Value.ShouldBe(1);
        var outcomeMeasurement = outcome.GetMeasurementSnapshot().ShouldHaveSingleItem();
        outcomeMeasurement.Value.ShouldBe(1);
        outcomeMeasurement.Tags["outcome"].ShouldBe("Delivered");
    }
}
