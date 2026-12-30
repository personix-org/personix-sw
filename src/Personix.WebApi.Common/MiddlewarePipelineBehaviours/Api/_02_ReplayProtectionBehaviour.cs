using Personix.Mediator;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Api;

/// <summary>
/// Step 2 of the api phase — rejects a packet we have already seen. A valid signature proves who wrote a
/// packet, never that they meant to send it twice: an attacker who captured a signed packet can replay it
/// verbatim, and the signature still checks out. For a reputation system that is the difference between one
/// vote and a thousand.
/// <para>
/// It runs before validation and routing because a replay is settled by identity alone — no point parsing
/// the route of a packet we are about to drop. It relies on the signature having been verified in the
/// transport phase, over the raw bytes, so the nonce it trusts is a signed one.
/// </para>
/// </summary>
internal sealed class ReplayProtectionBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // TODO(security): keep a per-sender seen-nonce set with a time window, drop a packet whose nonce
    // repeats, drop one whose timestamp falls outside the window. Both nonce and timestamp must live
    // inside the SIGNED region — an unsigned nonce is an attacker's free-text field.
    // TODO(design): the window bounds the memory (evict outside it), so pick it against the simulated
    // clock, not wall time — SimulationClock drives ticks, and a store keyed on DateTime.UtcNow cannot
    // be tested deterministically.
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        => next();
}
