using Personix.Networking.Serialization;

namespace Personix.Networking.Packets;

/// <summary>
/// A node-to-node message shaped like a standard HTTP request: a <see cref="PacketHead"/> (request
/// line + headers) and a <see cref="PacketBody"/> (payload + content metadata), kept as separate
/// objects just like an HTTP request separates head from content. The node routes
/// <see cref="PacketHead.Path"/> to a handler the same way a web API does. The node service serializes
/// the whole envelope (via <see cref="NodePacketSerializer"/>) before it goes through the gateway; the
/// recipient deserializes it back.
/// <para>
/// Not modelled here, because they belong a layer down and only to the serialized form: padding to a
/// constant size and the signature. Both live in <see cref="SerializedData"/>, which wraps the bytes
/// this envelope turns into — a signature can only cover bytes, and there is nothing to pad until there
/// are bytes to pad.
/// </para>
/// </summary>
public sealed record PacketEnvelope
{
    /// <summary>Request line and headers.</summary>
    public required PacketHead Head { get; init; }

    /// <summary>
    /// Payload and its content metadata, or null for a request that does not use one (GET, DELETE) —
    /// which is most of them. Null is the only way to say "no body": an empty <see cref="PacketBody"/>
    /// would still be written to the wire, and an HTTP GET sends nothing after its headers. That also
    /// leaves exactly one shape for "nothing", so no reader has to check for two.
    /// </summary>
    public PacketBody? Body { get; init; }
}
