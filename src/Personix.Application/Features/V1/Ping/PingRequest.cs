using Personix.Domain.Models;
using Personix.Mediator;

namespace Personix.Application.Features.V1.Ping;

/// <summary>
/// A trivial scaffold request that echoes its message back. It carries no domain meaning — it exists
/// to prove the mediator wiring end to end (registration, keyed sender, pipeline, handler) before the
/// real business requests arrive. <see cref="Sender"/> is the node the packet came from (null for a
/// locally-raised request), so a handler that wants to reply knows where to send it back.
/// </summary>
// TODO(domain): replace Ping with real business requests — when the first domain action lands
public sealed record PingRequest(string Message, NodeAddressModel? Sender = null) : IRequest<PingResponse>;
