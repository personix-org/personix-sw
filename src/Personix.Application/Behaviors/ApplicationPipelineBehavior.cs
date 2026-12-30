using Personix.Mediator;

namespace Personix.Application.Behaviors;

/// <summary>
/// Placeholder pipeline behavior for the Application (business) mediator — a no-op that just passes
/// the request down the chain. It exists to show where a behavior lives and how it registers; the
/// real business cross-cutting (validation, idempotence, …) slots in here, before or after
/// <c>next()</c> as needed.
/// </summary>
internal sealed class ApplicationPipelineBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        // TODO(pipeline): replace this no-op with real business steps (validation, idempotence, ETag) — as they land
        => next();
}
