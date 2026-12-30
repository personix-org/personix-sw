using Personix.Networking.Serialization;

namespace Personix.Networking.Enums;

/// <summary>
/// HTTP method of a packet's request line. Personix is a closed protocol controlling both ends, so the
/// set is small and fixed — an enum, not an open string (no typos like <c>"PSOT"</c>, and the wire stays
/// tight). Serialized by name via the shared <c>JsonStringEnumConverter</c> in
/// <see cref="NodePacketSerializer"/>. Add methods here when a route actually needs one — not before.
/// </summary>
public enum HttpMethodEnum : byte
{
    /// <summary>
    /// Read request, no body. (The <c>GET</c> method is idempotent, so a body is not expected.)
    /// </summary>
    Get,

    /// <summary>
    /// Create request, carries a body. (The <c>POST</c> method is not idempotent, so it is expected to carry a body.)
    /// </summary>
    Post,

    /// <summary>
    /// Replace request, carries a body. (The <c>PUT</c> method is idempotent, so it is expected to carry a body.)
    /// </summary>
    Put,

    /// <summary>
    /// Delete request, no body. (The <c>DELETE</c> method is idempotent, so a body is not expected.)
    /// </summary>
    Delete,

    /// <summary>
    /// Update request, carries a body. (The <c>PATCH</c> method is not idempotent, so it is expected to carry a body.)
    /// </summary>
    Patch,
}
