using Personix.Mediator;

namespace Personix.Application.Features.V1.Ping;

/// <summary>
/// Handles <see cref="PingRequest"/> by echoing the message. Internal — the mediator resolves it by
/// scanning this assembly, nothing references it directly. Scaffold only.
/// </summary>
internal sealed class PingHandler : IRequestHandler<PingRequest, PingResponse>
{
    public Task<PingResponse> Handle(PingRequest request, CancellationToken cancellationToken)
        => Task.FromResult(new PingResponse(request.Message));
}
