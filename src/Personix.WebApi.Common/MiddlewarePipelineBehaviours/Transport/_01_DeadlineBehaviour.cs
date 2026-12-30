using Personix.Mediator;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Transport;

/// <summary>
/// Step 1 of the transport phase — puts a ceiling on how long this node will spend on one inbound packet,
/// so a single sender cannot pin a handler open indefinitely. It opens the phase (just inside the crash
/// barrier) so the ceiling covers everything below it: verification, parsing, routing, the handler.
/// <para>
/// This is NOT the "slow read" timeout a real server has (<c>RequestHeadersTimeout</c>,
/// <c>MinRequestBodyDataRate</c>). Those guard a byte stream that arrives a little at a time, and there is
/// no such stream here — the gateway hands us the whole payload at once, already in memory, and in
/// production Kestrel owns that timeout anyway. What this bounds is the <em>processing</em> of an
/// already-arrived packet: a budget, not a read rate.
/// </para>
/// </summary>
internal sealed class DeadlineBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // TODO(pipeline): link a CancellationTokenSource with a timeout into the token passed downstream, so
    // the whole chain below observes the same deadline. On expiry, drop the packet — a timed-out packet is
    // an ordinary event, not an exception that escapes the node.
    // TODO(design): the budget must be measured against the SIMULATED clock, not wall time, or it cannot be
    // tested deterministically — the deadline has to advance with SimulationClock ticks. Size it from an
    // Options type bound at startup, not a magic number here.
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        => next();
}
