using Personix.Mediator;

namespace Personix.Environment.Api;

/// <summary>
/// Placeholder pipeline behavior for the API mediator (the simulation's WebApi-middleware stand-in) —
/// a no-op that just passes the request down the chain. It shows where and how an inbound behavior
/// registers; the real inbound steps (tracing from traceparent, authn, routing, cover guard) replace
/// it here.
/// </summary>
internal sealed class ApiPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        // TODO(pipeline): replace this no-op with real inbound steps (tracing, authn, routing, cover guard) — as they land
        => next();
}
