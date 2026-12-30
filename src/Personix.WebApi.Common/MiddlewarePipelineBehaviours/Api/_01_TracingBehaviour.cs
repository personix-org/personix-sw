using Personix.Mediator;
using Personix.WebApi.Common.MiddlewarePipelineBehaviours.Shared;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Api;

/// <summary>
/// Step 1 of the api phase — adopts the sender's trace so this node's work joins the caller's distributed
/// trace instead of starting a fresh, orphaned one. It runs at the top of the phase, just inside the shared
/// crash barrier, so every step below it (validation, routing, the handler) is recorded inside the
/// resulting activity.
/// <para>
/// It is the first step that needs the parsed head, which is why it opens the api phase rather than the
/// transport one: the traceparent lives in <c>Head.TraceParent</c>, and there is no head until the boundary
/// has deserialized the bytes the transport phase verified. Placed just inside
/// <see cref="ExceptionBoundaryBehaviour{TRequest,TResponse}"/> on purpose — a failure here is still
/// caught, and a caught failure below is still recorded in the trace.
/// </para>
/// </summary>
internal sealed class TracingBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // TODO(tracing): parse Head.TraceParent (and Head.TraceState) into an ActivityContext and start an
    // activity as its child — this is the tracing boundary where the wire-form string becomes a strong
    // type. Tag it with the route (Head.Path, Head.Method).
    // TODO(security): TraceParent is attacker-controlled — a malformed value must not throw here, fall
    // back to a new root activity. The From is safe to tag now (the transport phase verified its
    // signature), but only once the boundary's inner/outer cross-check has passed too.
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        => next();
}
