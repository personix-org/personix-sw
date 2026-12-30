using Personix.Mediator;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Api;

/// <summary>
/// Step 6 of the api phase, and its last — the final gate before the Application layer. Authentication
/// asked <em>who is this</em> and was answered by the signature check in the transport phase, over the raw
/// bytes. This asks the separate question: <em>may this node do this here</em>. Same split, same order as
/// <c>UseAuthentication</c> → <c>UseAuthorization</c>, and for the same reason — the decision is worthless
/// without a verified identity to decide about.
/// <para>
/// Last in the phase: it needs the route resolved by <see cref="RoutingBehaviour{TRequest,TResponse}"/>
/// above, and whatever it lets through goes straight to the handler.
/// </para>
/// </summary>
internal sealed class AuthorizationBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // TODO(security): decide per (verified sender, resolved route). Deny by default — an unrecognised
    // route or an unknown policy must fall through to "no", never to "yes".
    // TODO(design): the policy is a business rule (who may write reputation about whom), so the rule
    // itself belongs to the Application layer behind a port. This behavior asks the question and
    // enforces the answer, it does not encode the policy.
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        => next();
}
