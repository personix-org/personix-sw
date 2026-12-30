using System.Text;
using System.Text.Unicode;

namespace Personix.Networking.Serialization;

/// <summary>
/// Renders a packet body as something a human can read in a log line or a debugger watch window. Never
/// used on the wire — the wire form of a body is bytes, and its serialized form is base64, which stays
/// round-trip safe. This is the opposite trade: readable, lossy, and disposable.
/// </summary>
internal static class PacketBodyDebug
{
    /// <summary>How much of the body to render before cutting it off, in bytes.</summary>
    private const int MaxRenderedBytes = 256;

    /// <summary>
    /// Describes <paramref name="content"/> for a human: valid UTF-8 comes out as text (the common case
    /// while the payload is JSON), anything else as base64 (once it is compressed, encrypted or padded).
    /// Long bodies are truncated — a debug view that dumps a whole packet into a log line is a debug view
    /// nobody reads.
    /// </summary>
    public static string Describe(byte[]? content)
    {
        // Not "<no body>": a bodyless request has no PacketBody at all, so nothing calls this. A null here
        // means a body object was built around nothing, which the wire rejects and only our own code can
        // produce — say so plainly rather than dressing it up as the legal case.
        if (content is null)
            return "<null content>";

        if (content.Length == 0)
            return "<empty body>";

        var rendered = content.AsSpan(0, Math.Min(content.Length, MaxRenderedBytes));
        var suffix = content.Length > MaxRenderedBytes ? $"… ({content.Length} B total)" : $" ({content.Length} B)";

        // Utf8.IsValid over the whole body, not the truncated span: a multi-byte rune cut in half would
        // read as "binary" and flip an otherwise readable body to base64 purely because of where we cut.
        return Utf8.IsValid(content)
            ? $"{Encoding.UTF8.GetString(rendered)}{suffix}"
            : $"base64:{Convert.ToBase64String(rendered)}{suffix}";
    }
}
