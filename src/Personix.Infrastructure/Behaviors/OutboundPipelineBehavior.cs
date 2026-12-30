using Personix.Mediator;

namespace Personix.Infrastructure.Behaviors;

/// <summary>
/// Placeholder pipeline behavior for the outbound mediator — a no-op that just passes the request
/// down the chain. It shows where and how an outbound behavior registers; the real outbound steps
/// (sign, seal to constant size, inject traceparent) replace it here.
/// </summary>
internal sealed class OutboundPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        // TODO(pipeline): replace this no-op with real outbound steps (sign, seal to constant size, traceparent, retry) — as they land
        => next();
}
