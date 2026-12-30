using Personix.Mediator;
using Personix.WebApi.Common.Networking.Validation;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Api;

/// <summary>
/// Step 3 of the api phase — the receiver's policy on what shape of packet it accepts. Deserialization
/// between the phases only proved the bytes were parseable; that a route is well-formed, a required header
/// present, or a declared content type consistent with what actually arrived is a separate question, and
/// this is where it gets asked. Delegates to <see cref="HeadValidator"/> — the behavior asks the question,
/// the validator holds the rules.
/// <para>
/// The head only, on purpose. The head is a closed structure whose fields mean the same thing for every
/// packet, so it can be judged the moment one arrives. The body cannot: it is opaque bytes whose meaning
/// depends on the route, and the route is not resolved until
/// <see cref="RoutingBehaviour{TRequest,TResponse}"/> (step 5). Validating a body here would mean judging
/// something we do not yet know the type of. ASP.NET splits it the same way and in the same order — the
/// server checks the envelope, routing picks the endpoint, model binding turns the body into a DTO, and
/// only then does a validator see it.
/// </para>
/// <para>
/// So body rules do not belong to this layer at all. "A reputation score is between 0 and 100" is a
/// business rule and belongs beside its feature in the Application layer, next to its request — the way
/// the house template puts <c>CreateSubscriptionCommandValidator</c> in the feature folder. A central
/// "validate the whole packet" type would have to know every route and every payload shape, which makes
/// it the file every new feature edits.
/// </para>
/// <para>
/// Placed after replay protection (a duplicate is settled by identity alone, no point judging the shape of
/// a packet already destined for the bin) and before cover traffic and routing — both read head fields
/// whose shape is exactly what this step guarantees. (Rate limiting also reads From, and it already ran, in
/// the transport phase, over the outer From the signature proved — this step is why the inner head it will
/// route on is trustworthy too.)
/// </para>
/// </summary>
internal sealed class HeadValidationBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    // TODO(validation): run HeadValidator over Head and drop the packet when it fails — do not throw.
    // A malformed packet from an untrusted node is an expected event, not an exception.
    // TODO(validation): one head/body cross-check does belong here, because it needs no knowledge of the
    // payload type: ContentType set <=> Content is present. Declaring a type and sending nothing, or
    // sending bytes without declaring what they are, is malformed whatever the route turns out to be.
    // TODO(security): normalize Head.Path HERE, before RoutingBehaviour reads it — percent-decode, then
    // remove dot segments, then reject anything still suspicious. Kestrel does exactly this for a real
    // HTTP request (PathDecoder + PathNormalizer.RemoveDotSegments, RFC 3986 §5.2.4) and nothing does it
    // for us: Head.Path is a plain string lifted out of the payload, so "/api/v1/../admin" reaches
    // routing verbatim. Normalize once, at this single point, and let every step below trust the result
    // — two steps normalizing differently IS the vulnerability.
    // TODO(security): a rejection must not reveal WHICH rule failed, that turns the validator into an
    // oracle a prober can map the accepted shape with.
    // TODO(design): pick the approach — FluentValidation or a hand-rolled guard. The house standard
    // (templates/docs/architecture.md) says FluentValidation only and the template already wires it up
    // via AddValidatorsFromAssembly, so the burden of proof is on doing it differently here. It would be
    // a new NuGet dependency in this repo, so it is your call.
    public Task<TResponse> Handle(
        TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        => next();
}
