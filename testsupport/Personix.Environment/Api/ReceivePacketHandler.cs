using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Personix.Application;
using Personix.Application.Features.V1.Ping;
using Personix.Mediator;

namespace Personix.Environment.Api;

/// <summary>
/// Terminal handler of the API mediator — the simulation's stand-in for a WebApi endpoint. It injects
/// the Application mediator (a different keyed instance) and dispatches the packet into the business
/// layer, exactly as a real controller would. Scaffold routing for now: every packet maps to a
/// <see cref="PingRequest"/>; real Path→request routing comes later. Records the handled reply in the
/// <see cref="NodeInbox"/> so the full round trip is observable.
/// </summary>
internal sealed class ReceivePacketHandler(
    [FromKeyedServices(ApplicationServiceRegistration.MediatorKey)] ISender applicationMediator,
    NodeInbox inbox)
    : IRequestHandler<ReceivePacketRequest, ReceivePacketResult>
{
    public async Task<ReceivePacketResult> Handle(ReceivePacketRequest request, CancellationToken cancellationToken)
    {
        var body = request.Envelope.Body;
        var payload = body is null ? request.Envelope.Head.Path : Encoding.UTF8.GetString(body.Content);
        // TODO(routing): dispatch by Head.Path to the right request type instead of always PingRequest
        var reply = await applicationMediator.Send(
            new PingRequest(payload, request.Envelope.Head.From), cancellationToken);
        inbox.Handled.Add(reply.Message);
        return new ReceivePacketResult(Handled: true);
    }
}
