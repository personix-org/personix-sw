namespace Personix.Environment.Network;

/// <summary>
/// The body of a <see cref="PacketEnvelope"/> — the application payload. In the simulation this is
/// the live object handed straight to the handler, with no serialization round-trip: we don't burn
/// cycles serializing and re-parsing data that demonstrates nothing. The declared wire format lives
/// in <see cref="PacketHead.ContentType"/>. <see cref="Content"/> is null for a bodyless request
/// (e.g. GET). In production this would be serialized bytes; the simulation skips that.
/// </summary>
internal sealed record PacketBody
{
    /// <summary>The application payload object, or null for a bodyless request.</summary>
    public object? Content { get; init; }
}
