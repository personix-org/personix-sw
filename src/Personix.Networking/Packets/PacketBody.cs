using System.Diagnostics;
using Personix.Networking.Serialization;

namespace Personix.Networking.Packets;

/// <summary>
/// The body of a <see cref="PacketEnvelope"/> — the application payload as opaque bytes on the wire, its
/// format declared by <see cref="PacketHead.ContentType"/>. It is <see cref="byte"/>[] because the packet
/// is serialized end to end and the body stays opaque: the node service serializes the whole envelope, the
/// recipient deserializes it back. Bytes stay honest for the eventual encrypted payload, and readability
/// for logs and the debugger comes from <see cref="ToDebugString"/> (UTF-8 or base64), never from the wire
/// — that stays base64, round-trip safe.
/// <para>
/// A body only exists when there is something in it. A request that does not use one (GET, DELETE) has a
/// null <see cref="PacketEnvelope.Body"/>, not an empty body object, so <see cref="Content"/> is required
/// rather than nullable — a body carrying nothing is malformed, and the parser drops it.
/// </para>
/// <para>
/// Deliberately not generic over a payload type. The receiver cannot know what the body is supposed to be
/// until routing has resolved <see cref="PacketHead.Path"/>, so on the way in there is no type argument to
/// supply — the body is bytes, and typing them is a step that happens later, in the Application layer.
/// </para>
/// </summary>
[DebuggerDisplay("{ToDebugString(),nq}")]
public sealed record PacketBody
{
    /// <summary>The serialized application payload as bytes. Zero-length is legal, absent is not.</summary>
    public required byte[] Content { get; init; }

    /// <summary>Human-readable view of the body for logs and the debugger. See <see cref="PacketBodyDebug"/>.</summary>
    public string ToDebugString() => PacketBodyDebug.Describe(Content);
}
