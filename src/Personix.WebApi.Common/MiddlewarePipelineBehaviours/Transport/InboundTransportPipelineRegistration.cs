using Personix.Mediator;
using Personix.WebApi.Common.MiddlewarePipelineBehaviours.Shared;

namespace Personix.WebApi.Common.MiddlewarePipelineBehaviours.Transport;

/// <summary>
/// The first of the two inbound pipelines — the transport phase, which runs over the packet as raw bytes
/// (the opaque payload the gateway delivered), before anything deserializes it. It mirrors ASP.NET's
/// <em>connection</em> middleware (over the byte stream) as opposed to its <em>application</em> middleware
/// (over the parsed request): the real Kestrel has both, with the HTTP parser between them, and this is
/// that same split. The dividing question for every step is "does it need only the bytes, or already the
/// object?" — everything that needs only the bytes belongs here, so an attacker is turned away before a
/// single CPU cycle is spent parsing their input.
/// <para>
/// The list below IS the order. First registered is outermost — it runs first inbound and last outbound —
/// so read it top to bottom as the packet's path inward. The phase ends by handing the verified,
/// size-checked bytes back; deserialization into a <see cref="Personix.Networking.Packets.PacketEnvelope"/>
/// happens at the boundary, in the open, and the api phase (<see cref="Api.InboundApiPipelineRegistration"/>)
/// takes it from there.
/// </para>
/// <para>
/// File naming: the step number is a prefix on the <em>file</em> (<c>_03_…cs</c>), never on the type — the
/// same trick EF Core migrations use, so the folder listing reads in execution order instead of
/// alphabetically. This file is <c>_00_</c> because it is the contents page, not a step. The crash barrier
/// that opens the phase is <see cref="ExceptionBoundaryBehaviour{TRequest,TResponse}"/> from
/// <c>Shared/</c> — unnumbered because it frames both phases rather than belonging to this one.
/// </para>
/// </summary>
public static class InboundTransportPipelineRegistration
{
    /// <summary>
    /// DI key of the transport-phase mediator. The pair to <see cref="Api.InboundApiPipelineRegistration.MediatorKey"/>:
    /// the two inbound phases, the way <c>outbound</c> names the one outbound mediator.
    /// </summary>
    public const string MediatorKey = "inbound-transport";

    /// <summary>
    /// Adds the transport behaviors, in order, to a mediator configuration. Call it from the host composing
    /// the transport mediator — the real node and the simulation both.
    /// </summary>
    public static MediatorConfiguration AddInboundTransportPipeline(this MediatorConfiguration configuration)
        => configuration
            // Crash barrier — nothing below may take the node down on a hostile byte payload. Must stay first.
            .AddBehavior(typeof(ExceptionBoundaryBehaviour<,>))
            // 1. Bound the whole packet's processing time before any work is spent on it.
            .AddBehavior(typeof(DeadlineBehaviour<,>))
            // 2. Reject the wrong-sized packet before the parser ever sees it — the parser is attack surface.
            .AddBehavior(typeof(SizeGuardBehaviour<,>))
            // 3. Prove who signed these exact bytes. Everything after this may trust the outer From.
            .AddBehavior(typeof(SignatureVerificationBehaviour<,>))
            // 4. Cap the sender's work — keyed on the now-proven outer From, before a cycle is spent parsing.
            .AddBehavior(typeof(RateLimitBehaviour<,>));
}
