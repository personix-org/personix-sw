using Personix.Domain.Models;
using Personix.Networking.Enums;

namespace Personix.Networking.Packets;

/// <summary>
/// The head of a <see cref="PacketEnvelope"/> — the request line plus headers, like the head of an
/// HTTP request. <see cref="To"/> + <see cref="Method"/> + <see cref="Path"/> form the request line
/// (which node, what verb, which route); the rest are headers.
/// <para>
/// <see cref="From"/> is a return path carried inside the (opaque) packet, never handed to the
/// transport; <see cref="IsCoverTraffic"/> is an ordinary header, hidden from an observer only because
/// the transport encrypts and pads the whole message into fixed-size cells.
/// </para>
/// </summary>
public sealed record PacketHead
{
    /// <summary>The recipient node (onion authority) — the host the network routes to.</summary>
    public required NodeAddressModel To { get; init; }

    /// <summary>HTTP method of the request line — a closed <see cref="HttpMethodEnum"/>, serialized by name.</summary>
    public required HttpMethodEnum Method { get; init; }

    /// <summary>
    /// Relative route on the node, e.g. <c>/api/v1/inbound</c> — routed to a handler, composed from
    /// <see cref="Personix.Networking.NodeRoutes"/>. A relative path (not a full <c>Uri</c>): the host is
    /// already the <see cref="To"/> onion address, so only the path varies.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    /// W3C <c>traceparent</c> threading the trace across the hop. A string because that is its wire form;
    /// a strong type (<c>ActivityContext</c>) can wrap it at the tracing boundary later, off the wire.
    /// </summary>
    public required string TraceParent { get; init; }

    /// <summary>
    /// Return path / sender, when present. Carried inside the packet, never handed to the transport.
    /// <para>
    /// TODO(security): <c>From</c> is self-reported — do NOT trust it. Tor authenticates the target
    /// (dialing an <c>.onion</c>), never the sender. Authenticate by signature: a v3 <c>.onion</c>
    /// address IS an ed25519 public key, so verify the message signature against the pubkey derived
    /// from <c>From</c> (an authentication behavior on the API mediator; the sender signs in a
    /// signature behavior on the outbound mediator). Replay needs a nonce/timestamp in the signed body.
    /// </para>
    /// </summary>
    public NodeAddressModel? From { get; init; }

    /// <summary>Optional W3C <c>tracestate</c> companion to the traceparent — a string, its wire form.</summary>
    public string? TraceState { get; init; }

    /// <summary>Optional media type of the body — a header, like any HTTP <c>Content-Type</c>.</summary>
    public ContentTypeEnum? ContentType { get; init; }

    /// <summary>True for a decoy packet, dropped at the receive boundary after decryption.</summary>
    public bool IsCoverTraffic { get; init; }
}
