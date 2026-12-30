using Personix.Mediator;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Shared;

/// <summary>
/// The crash barrier, and the one behavior both inbound pipelines share. A packet arrives from a node we
/// do not trust, so nothing below may take this node down: everything from here inward is wrapped, logged
/// and swallowed. The ASP.NET equivalent is <c>UseExceptionHandler</c>, registered first for the same
/// reason — it can only catch what sits below it.
/// <para>
/// It is the outermost step of <em>each</em> pipeline, not of one. The transport phase and the api phase
/// are two separate mediators (bytes, then object), invoked one after the other with deserialization
/// between them, and a mediator only guards what runs inside its own chain. So each phase opens with this
/// same barrier — the transport phase must not crash on a hostile byte payload, and the api phase must not
/// crash on what the parser produced from it. Registered first in both
/// <see cref="Transport.InboundTransportPipelineRegistration"/> and
/// <see cref="Api.InboundApiPipelineRegistration"/>; registered second, an exception from the behavior
/// above it escapes.
/// </para>
/// <para>
/// It lives in <c>Shared/</c>, with no step number on the file, precisely because it is not a step of one
/// phase — it is the frame around both. The numbered files in <c>Transport/</c> and <c>Api/</c> are each
/// phase's own steps, in order; this is the guard that phase runs inside.
/// </para>
/// </summary>
internal sealed class ExceptionBoundaryBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // TODO(pipeline): wrap next() in try/catch — log the failure with the traceparent, never rethrow.
    // A malformed or hostile packet must produce a dropped packet, not a crashed node. Decide the
    // response shape: a bodyless "handled: false" reply, or no reply at all (no reply leaks less —
    // an error reply tells a prober its packet was parsed).
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        => next();
}
