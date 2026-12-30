using Personix.Networking.Packets;

namespace Personix.Networking;

/// <summary>
/// Node-to-node route constants, composed from a versioned base — the REST-ish paths a packet's
/// <see cref="PacketHead.Path"/> targets on the recipient. One place owns them so routes stay
/// consistent and versioned (<c>/api/v1/…</c>) instead of magic strings scattered across senders and
/// handlers. Parametric routes (e.g. <c>/api/v1/attestations/{id}</c>) get a small builder here when
/// they actually arrive — not before.
/// </summary>
public static class NodeRoutes
{
    /// <summary>Versioned API base every node route hangs off.</summary>
    public const string ApiV1 = "/api/v1";

    /// <summary>Inbound packet sink — where a delivered packet lands for dispatch.</summary>
    public const string Inbound = ApiV1 + "/inbound";
}
