using System.Text.Json;
using Personix.Domain.Models;
using Personix.Networking.Enums;
using Personix.Networking.Packets;
using Personix.Networking.Serialization;

namespace Personix.Application.Tests.Networking;

/// <summary>
/// The packet survives the JSON wire round trip: the sender (return path), the recipient, the route,
/// the content type and the body all come back intact, so a node on the far side reconstructs exactly
/// what was sent. This is the serialization the node service actually runs before the gateway — no
/// shortcut — so the simulation exercises the same wire format as production.
/// <para>
/// The wire form is also where the contract is enforced, because it is the only place a remote node can
/// reach: anything malformed has to die here, in the parser, not three layers down.
/// </para>
/// </summary>
public sealed class NodePacketSerializerTests
{
    [Fact]
    public void Envelope_SurvivesTheJsonRoundTrip()
    {
        var original = new PacketEnvelope
        {
            Head = new PacketHead
            {
                To = new NodeAddressModel("recipient.onion"),
                From = new NodeAddressModel("sender.onion"),
                Method = HttpMethodEnum.Post,
                Path = "/inbound",
                TraceParent = "00-abc-def-01",
                ContentType = ContentTypeEnum.Json,
            },
            Body = new PacketBody { Content = Encoding.UTF8.GetBytes("hello") },
        };

        var json = NodePacketSerializer.Serialize(original);
        var roundTripped = NodePacketSerializer.Deserialize(json);

        // byte[] Content has reference equality under records, so compare the head (value-equal) and the
        // body bytes (Shouldly does a sequence compare) separately rather than the whole envelope. This
        // packet has a body, so neither side is the null bodyless case — assert that, then read through it.
        roundTripped.Head.ShouldBe(original.Head);
        roundTripped.Body.ShouldNotBeNull();
        roundTripped.Body.Content.ShouldBe(original.Body!.Content);
    }

    [Fact]
    public void Serialize_WritesEnumsAsNames_ForReadableWireLogs()
    {
        var packet = new PacketEnvelope
        {
            Head = new PacketHead
            {
                To = new NodeAddressModel("recipient.onion"),
                Method = HttpMethodEnum.Post,
                Path = "/inbound",
                TraceParent = "00-abc-def-01",
                ContentType = ContentTypeEnum.Json,
            },
        };

        var json = NodePacketSerializer.Serialize(packet);

        json.ShouldContain("\"Json\"");
        json.ShouldNotContain("\"ContentType\":0");
    }

    [Fact]
    public void BodylessRequest_SendsNoBodyAtAll()
    {
        // An HTTP GET sends nothing after the headers, so neither does this. An empty body object would
        // be bytes the protocol we are modelling never puts on a wire — the shape has to match even where
        // an empty placeholder would be more convenient to read on our side.
        var get = new PacketEnvelope
        {
            Head = new PacketHead
            {
                To = new NodeAddressModel("recipient.onion"),
                Method = HttpMethodEnum.Get,
                Path = "/identity",
                TraceParent = "00-abc-def-01",
            },
        };

        var json = NodePacketSerializer.Serialize(get);

        json.ShouldNotContain("Body");
        NodePacketSerializer.Deserialize(json).Body.ShouldBeNull();
    }

    [Fact]
    public void ABodyThatCarriesNothing_IsRejected()
    {
        // "No body" is Body == null and nothing else. A body object with no content is not a bodyless
        // request, it is a malformed one — two ways to say the same thing is one way too many, and the
        // one that survives is the one the wire already has.
        var contentless = """
            {"Head":{"To":{"Address":"recipient.onion"},"Method":"Post","Path":"/inbound","TraceParent":"00-abc-def-01"},"Body":{}}
            """;

        Should.Throw<JsonException>(() => NodePacketSerializer.Deserialize(contentless));
    }

    [Fact]
    public void ANullWhereTheContractPromisesAValue_IsRejected()
    {
        // `required` only checks that the key is present, never that its value is usable, so a null slips
        // straight into a non-nullable property. A remote node could null out every field on the contract
        // and the packet would parse clean, then throw further down — in routing, past the point where
        // "drop the packet" is still the answer.
        var nullPath = """
            {"Head":{"To":{"Address":"recipient.onion"},"Method":"Get","Path":null,"TraceParent":"00-abc-def-01"}}
            """;

        Should.Throw<JsonException>(() => NodePacketSerializer.Deserialize(nullPath));
    }
}
