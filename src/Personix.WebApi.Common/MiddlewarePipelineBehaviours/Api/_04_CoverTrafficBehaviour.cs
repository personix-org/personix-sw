using Personix.Mediator;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Api;

/// <summary>
/// Step 4 of the api phase — drops decoy traffic. Cover packets exist so an observer cannot tell a busy
/// node from an idle one: they are real, well-formed, signed packets that simply carry no meaning. This is
/// where the pretence ends and they go no further.
/// <para>
/// It sits after validation (a decoy is held to the same shape as any packet — a malformed one is a bug or
/// a probe, worth rejecting as malformed rather than silently eating) and before routing (a decoy must not
/// reach a handler). It runs in the api phase and not the transport one because a decoy is
/// indistinguishable from a real packet until decrypted and parsed — <c>IsCoverTraffic</c> is a head field,
/// invisible in the bytes, which is exactly what makes it a decoy.
/// </para>
/// </summary>
internal sealed class CoverTrafficBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // TODO(pipeline): when Head.IsCoverTraffic, short-circuit — return the "handled" result WITHOUT
    // calling next(). Do not log it as a handled packet, that would defeat the point of the decoy.
    // TODO(security): a decoy must be indistinguishable from a real packet to anyone watching this node
    // from the outside — same reply shape, same timing. Returning instantly while a real packet takes
    // milliseconds turns IsCoverTraffic into a side channel that hands the observer exactly the signal
    // cover traffic was meant to hide.
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        => next();
}
