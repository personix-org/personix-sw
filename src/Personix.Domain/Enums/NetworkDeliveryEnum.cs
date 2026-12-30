namespace Personix.Domain.Enums;

/// <summary>
/// Outcome of handing a packet to the network layer — the transport-level answer, not the application
/// reply. The network decides it from the recipient's presence and state: it exists and is reachable,
/// it does not exist at all, or it exists but is currently offline.
/// </summary>
public enum NetworkDeliveryEnum : byte
{
    /// <summary>The recipient node received the packet for processing.</summary>
    Delivered,

    /// <summary>No such node is on the network (nothing to deliver to).</summary>
    Unreachable,

    /// <summary>The node exists but is offline right now.</summary>
    Offline,
}
