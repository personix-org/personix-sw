using System.Text.Json;
using System.Text.Json.Serialization;
using Personix.Networking.Packets;

namespace Personix.Networking.Serialization;

/// <summary>
/// Turns a <see cref="PacketEnvelope"/> into its wire form and back. This is the boundary where a packet
/// stops being an object and becomes bytes — the same conversion runs in production and in the
/// simulation, deliberately: it is what makes a packet opaque to everything downstream, and skipping it
/// in tests would mean two nodes sharing one object graph, which no real pair of nodes ever does.
/// <para>
/// JSON while the protocol is being designed, because a readable wire form is worth more than compactness
/// right now. Nothing above this class knows the format, so a swap to a binary encoding is local.
/// </para>
/// </summary>
public static class NodePacketSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        // Enums by name: a wire log that says "Json" beats one that says 1, and a reordered enum can no
        // longer silently change the meaning of packets already in flight.
        Converters = { new JsonStringEnumConverter() },
        // An absent Body, ContentType or From means "not used" — no point spending wire bytes saying so,
        // and a GET that shipped an empty body object would not be the shape it is modelled on.
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        // `required` only asserts that a key is present, never that its value is usable, so without this a
        // remote node writes {"Path":null} and gets a PacketHead whose non-nullable Path is null — parsed
        // clean, dropped nowhere, and thrown much further down where the answer is no longer "drop it".
        // Every non-nullable property on the contract depends on this line.
        RespectNullableAnnotations = true,
    };

    /// <summary>Serializes an envelope to its JSON wire form. Body bytes travel as base64.</summary>
    public static string Serialize(PacketEnvelope envelope) => JsonSerializer.Serialize(envelope, Options);

    /// <summary>
    /// Deserializes a payload received from the transport. Throws on malformed input — the caller decides
    /// what that means, and at the receive boundary the answer is always "drop the packet", never "throw
    /// at the node". A remote node must not be able to raise an exception here that anyone lets escape.
    /// </summary>
    public static PacketEnvelope Deserialize(string payload)
        => JsonSerializer.Deserialize<PacketEnvelope>(payload, Options)
           ?? throw new JsonException("Payload deserialized to null — not a packet envelope.");
}
