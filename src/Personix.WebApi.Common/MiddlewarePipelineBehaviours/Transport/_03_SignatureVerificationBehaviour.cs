using Personix.Mediator;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Transport;

/// <summary>
/// Step 3 of the transport phase — the one authentication step, and the reason the whole phase runs over
/// bytes rather than an object. Tor proves which node you dialled, never who dialled you, so the sender a
/// packet claims to be from is an unproven claim until its signature is checked. A v3 <c>.onion</c> address
/// IS an ed25519 public key, so the check is: did the key named by the outer <c>From</c> sign these exact
/// bytes? If not, the packet is dropped here, and nothing below — including the parser — ever sees it.
/// <para>
/// It must run over the raw bytes, and it must run before deserialization, which is the whole reason this
/// is a transport step and not an api one. A signature covers bytes, never an object graph, and the parser
/// must not be exercised on input from an unauthenticated sender. It mirrors <c>NodeService</c> on the way
/// out — serialize, then sign — read backwards.
/// </para>
/// <para>
/// TODO(pipeline): today the live check still runs in the receive boundary (<c>SimulatedNodeHost</c>,
/// <c>OnionAddress.VerifySignature</c>) because that is the only place wired to real packets. This is its
/// pipeline home: when the boundary moves into this assembly and calls the transport mediator, the check
/// relocates here and the boundary stops doing it by hand. Until then this is the placeholder marking where
/// it belongs. Verifying twice would be the bug — one place owns it.
/// </para>
/// </summary>
internal sealed class SignatureVerificationBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // TODO(security): verify the outer From's key signed the payload bytes; drop on failure (never throw —
    // a bad signature from a stranger is an ordinary event). The proven From is what every step below,
    // in both phases, is allowed to trust; the inner From is cross-checked against it at the boundary
    // right after deserialization, so a packet cannot be verified as one node and act as another.
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        => next();
}
