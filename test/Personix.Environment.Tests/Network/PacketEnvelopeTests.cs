using System.Net.Http;
using Personix.Domain.Models;
using Personix.Environment.Enums;
using Personix.Environment.Network;

namespace Personix.Environment.Tests.Network;

/// <summary>
/// The envelope is a node-to-node message shaped like a standard HTTP request, with the head
/// (request line + headers) and the body (payload + content metadata) as separate objects. Routing
/// a path to a handler is the node's job, just like a web API. Constant size and decoy-invisibility
/// are the transport's job, not the message's — here the cover-traffic flag is an ordinary header.
/// </summary>
public sealed class PacketEnvelopeTests
{
    private static readonly NodeAddressModel Recipient = new("abcdefghijklmnop.onion");
    private static readonly NodeAddressModel Sender = new("zyxwvutsrqponmlk.onion");

    [Fact]
    public void Head_CarriesTheRequestLineAndHeaders()
    {
        var head = new PacketHead
        {
            To = Recipient,
            Method = HttpMethod.Post,
            Path = "/attestations/42",
            TraceParent = "00-abc-def-01",
            From = Sender,
        };

        head.To.ShouldBe(Recipient);
        head.Method.ShouldBe(HttpMethod.Post);
        head.Path.ShouldBe("/attestations/42");
        head.TraceParent.ShouldBe("00-abc-def-01");
        head.From.ShouldBe(Sender);
    }

    [Fact]
    public void Body_CarriesItsContentObject()
    {
        var content = new { AttestationId = 42 };

        var body = new PacketBody { Content = content };

        body.Content.ShouldBeSameAs(content);
    }

    [Fact]
    public void Head_CarriesContentTypeAsAHeader()
    {
        var head = new PacketHead
        {
            To = Recipient,
            Method = HttpMethod.Post,
            Path = "/attestations/42",
            TraceParent = "00-abc-def-01",
            ContentType = ContentTypeEnum.Json,
        };

        head.ContentType.ShouldBe(ContentTypeEnum.Json);
    }

    [Fact]
    public void Envelope_ComposesHeadAndBody()
    {
        var head = new PacketHead
        {
            To = Recipient,
            Method = HttpMethod.Post,
            Path = "/attestations/42",
            TraceParent = "00-abc-def-01",
        };
        var body = new PacketBody { Content = new { AttestationId = 42 } };

        var envelope = new PacketEnvelope { Head = head, Body = body };

        envelope.Head.ShouldBe(head);
        envelope.Body.ShouldBe(body);
    }

    [Fact]
    public void Envelope_DefaultsToAnEmptyBody()
    {
        var envelope = new PacketEnvelope
        {
            Head = new PacketHead
            {
                To = Recipient,
                Method = HttpMethod.Get,
                Path = "/identity",
                TraceParent = "00-abc-def-01",
            },
        };

        envelope.Body.Content.ShouldBeNull();
    }

    [Fact]
    public void Head_DefaultsToRealTraffic_WithNoReturnPath()
    {
        var head = new PacketHead
        {
            To = Recipient,
            Method = HttpMethod.Get,
            Path = "/identity",
            TraceParent = "00-abc-def-01",
        };

        head.IsCoverTraffic.ShouldBeFalse();
        head.From.ShouldBeNull();
        head.TraceState.ShouldBeNull();
        head.ContentType.ShouldBeNull();
    }

    [Fact]
    public void Head_CanBeMarkedAsCoverTraffic()
    {
        var head = new PacketHead
        {
            To = Recipient,
            Method = HttpMethod.Post,
            Path = "/noise",
            TraceParent = "00-abc-def-01",
            IsCoverTraffic = true,
        };

        head.IsCoverTraffic.ShouldBeTrue();
    }
}
