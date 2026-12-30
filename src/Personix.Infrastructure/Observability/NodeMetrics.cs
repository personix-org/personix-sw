using System.Diagnostics.Metrics;
using Personix.Domain.Enums;

namespace Personix.Infrastructure.Observability;

/// <summary>
/// The node's outbound metrics, on a single <see cref="Meter"/> named after the node service. Instrument
/// names follow the house convention (kebab-case, <c>.count</c> suffix). These are production instruments —
/// the same node binary emits them in the real app and in the simulation. The meter is created via
/// <see cref="IMeterFactory"/>, so each composed node/container gets its own — isolated (and unit-testable),
/// no global shared meter leaking measurements across tests.
/// </summary>
internal sealed class NodeMetrics
{
    /// <summary>Meter name — the node service. Fed to <c>AddServiceDefaults(customMetersNames)</c> later.</summary>
    public const string MeterName = "personix-node";

    private readonly Counter<long> _packetsSent;
    private readonly Counter<long> _deliveryOutcome;

    public NodeMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);
        _packetsSent = meter.CreateCounter<long>("packets-sent.count");
        _deliveryOutcome = meter.CreateCounter<long>("delivery-outcome.count");
    }

    /// <summary>Record one outbound packet plus its transport-level outcome (as an <c>outcome</c> tag).</summary>
    public void RecordSent(NetworkDeliveryEnum outcome)
    {
        _packetsSent.Add(1);
        _deliveryOutcome.Add(1, new KeyValuePair<string, object?>("outcome", outcome.ToString()));
    }
}
