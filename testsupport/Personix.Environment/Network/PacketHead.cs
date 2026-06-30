using System.Net.Http;
using Personix.Domain.Models;
using Personix.Environment.Enums;

namespace Personix.Environment.Network;

/// <summary>
/// The head of a <see cref="PacketEnvelope"/> — the request line plus headers, like the head of an
/// HTTP request. <see cref="To"/> + <see cref="Method"/> + <see cref="Path"/> form the request line
/// (which node, what verb, which route); the rest are headers.
/// <para>
/// <see cref="From"/> is a return path, not exposed on the wire; <see cref="IsCoverTraffic"/> is an
/// ordinary header, hidden from an observer only because the transport encrypts and pads the whole
/// message into fixed-size cells.
/// </para>
/// </summary>
internal sealed record PacketHead
{
    /// <summary>The recipient node (onion authority) — the host the network routes to.</summary>
    public required NodeAddressModel To { get; init; }

    /// <summary>HTTP method of the request line.</summary>
    public required HttpMethod Method { get; init; }

    /// <summary>URL route on the node, e.g. <c>/attestations/42</c> — routed to a handler.</summary>
    public required string Path { get; init; }

    /// <summary>W3C <c>traceparent</c> threading the trace across the hop.</summary>
    public required string TraceParent { get; init; }

    /// <summary>Return path / sender, when present. Not exposed on the wire.</summary>
    public NodeAddressModel? From { get; init; }

    /// <summary>Optional W3C <c>tracestate</c> companion to the traceparent.</summary>
    public string? TraceState { get; init; }

    /// <summary>Optional media type of the body — a header, like any HTTP <c>Content-Type</c>.</summary>
    public ContentTypeEnum? ContentType { get; init; }

    /// <summary>True for a decoy packet, dropped at the receive boundary after decryption.</summary>
    public bool IsCoverTraffic { get; init; }
}
