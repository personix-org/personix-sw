using Personix.Mediator;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Transport;

/// <summary>
/// Step 4 of the transport phase, and its last — caps how much work one sender can ask of this node. It is
/// placed here, at the end of the byte phase, on purpose: it comes right after
/// <see cref="SignatureVerificationBehaviour{TRequest,TResponse}"/> has proven the outer <c>From</c>, so
/// the limit can be keyed on a real identity rather than a claim, and it runs BEFORE deserialization, so a
/// flood is turned away without spending a single parse on it. Rejecting has to cost less than handling, or
/// the limiter becomes the amplifier it was meant to stop — and nothing is cheaper than dropping before the
/// parser.
/// <para>
/// Keyed on the outer <c>From</c> (the <see cref="Personix.Networking.Serialization.SerializedData.From"/>
/// the signature just proved), not the inner <c>Head.From</c> — this phase has only the bytes, the head is
/// not parsed yet, and the two are cross-checked at the boundary anyway. The ASP.NET <c>UseRateLimiter</c>
/// sits after routing because its policy is per-endpoint; this one is per-sender for the packet as a whole,
/// so it needs no route and belongs before parsing. A per-route limit, if it is ever wanted, would be a
/// separate step down in the api phase, after routing.
/// </para>
/// </summary>
internal sealed class RateLimitBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // TODO(pipeline): fixed window per outer From, short-circuit when over the limit. Sizing goes in an
    // Options type bound at startup (RateLimits section), not a magic number here.
    // TODO(design): count against the SIMULATED clock, not wall time, or the limiter cannot be tested —
    // the window has to advance with SimulationClock ticks.
    // TODO(security): an unknown sender is the normal case in an open network, so a global fallback
    // bucket is needed too, otherwise a flood of fresh identities walks straight past a per-From limit.
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        => next();
}
