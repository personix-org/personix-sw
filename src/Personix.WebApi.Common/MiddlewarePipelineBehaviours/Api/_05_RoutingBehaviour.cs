using Personix.Mediator;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Api;

/// <summary>
/// Step 5 of the api phase — turns <c>Head.Method</c> + <c>Head.Path</c> into the request type this node
/// will actually handle, the way <c>UseRouting</c> resolves an endpoint. Everything above treats the packet
/// as an opaque envelope; from here down it has a destination, and this is where the body finally gets a
/// type — the point at which the opaque <c>Body</c> bytes are deserialized into the request the resolved
/// handler expects.
/// <para>
/// It runs late for the same reason ASP.NET routes after the security basics: resolving a route is
/// meaningless for a packet that was going to be dropped anyway, and
/// <see cref="AuthorizationBehaviour{TRequest,TResponse}"/> below needs the resolved route to decide
/// whether this sender may reach it.
/// </para>
/// </summary>
internal sealed class RoutingBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // TODO(routing): map (Head.Method, Head.Path) to a request type, composing paths from NodeRoutes —
    // no route table of magic strings. An unknown route drops the packet here, it must never fall
    // through to a default handler. This replaces the scaffold in ReceivePacketHandler, which currently
    // maps every packet to PingRequest regardless of Path. This is also where Body.Content is deserialized
    // into that request type — the second deserialization, the one the transport phase deliberately is not.
    // TODO(security): match the route exactly, never by prefix or normalized/unescaped form — path
    // confusion (trailing slash, %2f, case) is how a caller reaches a route the authorization step
    // below thought it was guarding.
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        => next();
}
