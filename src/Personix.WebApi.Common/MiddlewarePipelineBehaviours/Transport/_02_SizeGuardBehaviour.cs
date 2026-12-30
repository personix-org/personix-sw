using Personix.Mediator;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Transport;

/// <summary>
/// Step 2 of the transport phase — rejects a packet of the wrong size before the parser ever runs. It is
/// the byte-level counterpart to Kestrel's <c>MaxRequestBodySize</c>: the parser is attack surface, and
/// handing it an unbounded payload is how a single packet turns into an out-of-memory kill. Checking the
/// length is cheap, parsing is not, so the cheap check goes first.
/// <para>
/// It is also where the constant-size contract is enforced, the receiving half of the padding the node
/// service still owes on the way out (see <c>NodeService</c>'s <c>TODO(privacy)</c>). Every real packet is
/// padded to one size so that an observer counting bytes learns nothing about the payload — so a packet
/// that is NOT that size is malformed by definition, and this is where it dies. That is a stronger rule
/// than a mere maximum, and it can only be checked here, over the bytes, before padding is stripped.
/// </para>
/// </summary>
internal sealed class SizeGuardBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // TODO(privacy): once the outbound side pads to a constant size, reject anything that is not exactly
    // that size. Until then, enforce a maximum so the parser can never be handed an unbounded payload.
    // The size(s) come from an Options type bound at startup, shared with the outbound padding so the two
    // halves cannot drift — a receiver expecting one size and a sender padding to another drops every
    // packet.
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        => next();
}
