using Personix.Mediator;
using Personix.WebApi.Common.MiddlewarePipelineBehaviours.Shared;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Api;

/// <summary>
/// The second of the two inbound pipelines — the api phase, which runs over the deserialized
/// <see cref="Personix.Networking.Packets.PacketEnvelope"/> after the transport phase
/// (<see cref="Transport.InboundTransportPipelineRegistration"/>) has checked the bytes and the boundary
/// has parsed them. It mirrors ASP.NET's <em>application</em> middleware, over a request whose head is
/// parsed and readable while its body is still opaque bytes — exactly what <c>HttpContext</c> is, and
/// exactly what a <see cref="Personix.Networking.Packets.PacketEnvelope"/> is: <c>Head</c> structured,
/// <c>Body</c> still bytes until routing says what they are.
/// <para>
/// The list below IS the order. First registered is outermost — it runs first inbound and last outbound —
/// so read it top to bottom as the packet's path inward. Inserting a step means putting a line in the right
/// place here, and nothing else.
/// </para>
/// <para>
/// Steps that are NOT here, on purpose. Ahead of this phase, over the raw bytes: the size check and the
/// signature verification (the transport phase) and the deserialization between the two phases — a
/// signature can only cover the bytes that were signed, and the parser must not see unverified input.
/// Behind this phase, in the Application layer: validation of the body, which cannot happen until routing
/// (step 5) has resolved what the payload is supposed to be, and whose rules are per-feature business rules
/// anyway.
/// </para>
/// <para>
/// File naming: the step number is a prefix on the <em>file</em> (<c>_03_…cs</c>), never on the type — the
/// EF Core migration trick, so the folder listing reads in execution order. This file is <c>_00_</c>
/// because it is the contents page. The crash barrier that opens the phase is
/// <see cref="ExceptionBoundaryBehaviour{TRequest,TResponse}"/> from <c>Shared/</c> — unnumbered because it
/// frames both phases rather than belonging to this one.
/// </para>
/// </summary>
public static class InboundApiPipelineRegistration
{
    /// <summary>
    /// DI key of the api-phase mediator. The pair to
    /// <see cref="Transport.InboundTransportPipelineRegistration.MediatorKey"/>: the two inbound phases.
    /// </summary>
    public const string MediatorKey = "inbound-api";

    /// <summary>
    /// Adds the api behaviors, in order, to a mediator configuration. Call it from the host composing the
    /// api mediator — the real node and the simulation both.
    /// </summary>
    public static MediatorConfiguration AddInboundApiPipeline(this MediatorConfiguration configuration)
        => configuration
            // Crash barrier — nothing below may take the node down on what the parser produced. Must stay first.
            .AddBehavior(typeof(ExceptionBoundaryBehaviour<,>))
            // 1. Adopt the sender's trace, so every step below is recorded inside it.
            .AddBehavior(typeof(TracingBehaviour<,>))
            // 2. Drop a packet we have already seen — settled by identity, before any parsing of intent.
            .AddBehavior(typeof(ReplayProtectionBehaviour<,>))
            // 3. Reject a malformed head before anything reads meaning into it. The head only — the body's
            //    shape depends on the route, which step 5 has not resolved yet.
            .AddBehavior(typeof(HeadValidationBehaviour<,>))
            // 4. Drop decoys — after validation (held to the same shape), before they cost a real budget.
            .AddBehavior(typeof(CoverTrafficBehaviour<,>))
            // 5. Resolve Method + Path to a request type — the packet finally gets a destination.
            .AddBehavior(typeof(RoutingBehaviour<,>))
            // 6. May this verified sender reach that resolved route? Last gate before Application.
            .AddBehavior(typeof(AuthorizationBehaviour<,>));
}
