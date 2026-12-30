namespace Personix.Environment.Api;

/// <summary>
/// Per-node record of what the node actually handled — the simulation's observability seam. A real
/// node would emit telemetry; here we keep an in-memory list so a test can assert a packet travelled
/// the whole stack and was handled. Registered as a singleton per node, so each node has its own.
/// </summary>
internal sealed class NodeInbox
{
    public List<string> Handled { get; } = [];
}
