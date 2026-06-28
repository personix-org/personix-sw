using Personix.Domain.Models;

namespace Personix.Application.Ports;

/// <summary>
/// Port for outbound communication with another node. The real implementation runs over Tor
/// (Infrastructure), the simulated one over an in-memory network (Environment).
/// </summary>
public interface ITransport
{
    Task ConnectAsync(CancellationToken cancellationToken);
    Task DisconnectAsync(CancellationToken cancellationToken);
    Task<bool> SendAsync(NodeAddressModel address, string message, CancellationToken cancellationToken);
}
