using Personix.Domain.Models;
using Personix.Environment.Enums;

namespace Personix.Environment.Models;

/// <summary>
/// A node registered in the simulated network — its address and current reachability.
/// State is mutable so a test can simulate an outage (node.State = Offline).
/// </summary>
internal sealed class SimulatedNode(NodeAddressModel address, NodeStateEnum state = NodeStateEnum.Offline)
{
    public NodeAddressModel Address { get; } = address;

    public NodeStateEnum State { get; set; } = state;
}
