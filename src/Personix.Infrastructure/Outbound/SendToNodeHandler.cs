using Personix.Application.Features.V1.Outbound;
using Personix.Application.Ports;
using Personix.Domain.Enums;
using Personix.Mediator;

namespace Personix.Infrastructure.Outbound;

/// <summary>
/// Terminal handler of the outbound mediator pipeline. After the pipeline behaviors have run over the
/// <see cref="SendToNodeRequest"/> (sign, seal, traceparent — later), this hands it to the
/// <see cref="INodeService"/>, which prepares the packet and pushes it through the gateway.
/// </summary>
internal sealed class SendToNodeHandler(INodeService nodeService)
    : IRequestHandler<SendToNodeRequest, NetworkDeliveryEnum>
{
    public Task<NetworkDeliveryEnum> Handle(SendToNodeRequest request, CancellationToken cancellationToken)
        => nodeService.SendAsync(request.Recipient, request.Body, cancellationToken);
}
