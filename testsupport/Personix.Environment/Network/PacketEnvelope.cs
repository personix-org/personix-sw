namespace Personix.Environment.Network;

/// <summary>
/// A node-to-node message shaped like a standard HTTP request: a <see cref="PacketHead"/> (request
/// line + headers) and a <see cref="PacketBody"/> (payload + content metadata), kept as separate
/// objects just like an HTTP request separates head from content. The node routes
/// <see cref="PacketHead.Path"/> to a handler the same way a web API does.
/// <para>
/// Constant size and decoy-invisibility are deliberately NOT modelled here — they belong to the
/// transport (the simulated Tor layer encrypts and pads the whole message into fixed-size cells).
/// </para>
/// </summary>
internal sealed record PacketEnvelope
{
    /// <summary>Request line and headers.</summary>
    public required PacketHead Head { get; init; }

    /// <summary>Payload and its content metadata. Defaults to an empty body.</summary>
    public PacketBody Body { get; init; } = new();
}
