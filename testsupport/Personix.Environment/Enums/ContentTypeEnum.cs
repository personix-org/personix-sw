namespace Personix.Environment.Enums;

/// <summary>
/// Media type of a packet body. Personix is a closed protocol controlling both ends, so the set of
/// formats is small and fixed — an enum, not an open MIME string. Maps to a real media type only at
/// the wire boundary (e.g. <see cref="Json"/> → <c>application/json</c>). Add formats here when a
/// message actually needs one — not before.
/// </summary>
internal enum ContentTypeEnum : byte
{
    /// <summary>Structured payload, <c>application/json</c>.</summary>
    Json,
}
