namespace Personix.WebApi.Common.Networking.Validation;

/// <summary>
/// Validates a packet head at the receive boundary — the recipient's policy for what it accepts
/// (well-formed route, required headers, sane From). Lives in WebApi.Common because validation is the
/// receiver's concern, not part of the wire contract: two nodes can agree on the shape of a packet and
/// still disagree on which ones they are willing to answer. Called from
/// <see cref="MiddlewarePipelineBehaviours.Api.HeadValidationBehaviour{TRequest,TResponse}"/> (step 3 of
/// the api phase). Placeholder until the rules land.
/// <para>
/// The head only, and there is no body counterpart on purpose. The head means the same thing for every
/// packet, so its rules are universal and belong here. The body is opaque bytes whose meaning depends on
/// the route, so its rules are per-feature business rules and belong beside their request in the
/// Application layer — after routing has resolved what the payload even is.
/// </para>
/// </summary>
// TODO(validation): validate PacketHead (route shape, required headers, From present when signed) —
// pick the approach (FluentValidation vs. a hand-rolled guard) when the first real rule arrives.
internal sealed class HeadValidator
{
}
