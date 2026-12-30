using System.Text;
using Personix.Domain.Models;
using Personix.Networking.Addressing;

namespace Personix.Application.Tests.Networking;

/// <summary>
/// Tor authenticates the node you dial, never the node dialling you — so a <c>From</c> on an inbound packet
/// is a claim, not a fact, and only a signature turns it into one. For a reputation system that gap is the
/// whole ballgame: without this, anyone can post anything about anyone under someone else's address.
/// <para>
/// Verification takes nothing but the sender's address, because the address is the public key.
/// </para>
/// </summary>
public sealed class PacketSignatureTests
{
    private static readonly byte[] Payload = Encoding.UTF8.GetBytes("a packet that was really sent");

    [Fact]
    public void Signature_FromANode_VerifiesAgainstItsAddress()
    {
        var sender = NodeKeyPair.Generate();

        var signature = sender.Sign(Payload);

        OnionAddress.VerifySignature(sender.Address, Payload, signature).ShouldBeTrue();
    }

    [Fact]
    public void Signature_DoesNotVerify_ForAnotherNodesAddress()
    {
        var sender = NodeKeyPair.Generate();
        var impostor = NodeKeyPair.Generate();

        var signature = sender.Sign(Payload);

        // The forged From: claiming to be someone whose key never touched this payload.
        OnionAddress.VerifySignature(impostor.Address, Payload, signature).ShouldBeFalse();
    }

    [Fact]
    public void Signature_DoesNotVerify_WhenThePayloadWasTouchedInFlight()
    {
        var sender = NodeKeyPair.Generate();
        var signature = sender.Sign(Payload);

        var tampered = Payload.ToArray();
        tampered[0] ^= 0xFF;

        OnionAddress.VerifySignature(sender.Address, tampered, signature).ShouldBeFalse();
    }

    [Fact]
    public void VerifySignature_ReturnsFalse_ForAnUnparseableAddress()
    {
        var sender = NodeKeyPair.Generate();
        var signature = sender.Sign(Payload);

        // Garbage arrives from untrusted nodes — it must be a "no", never an exception.
        OnionAddress.VerifySignature(new NodeAddressModel("self.onion"), Payload, signature).ShouldBeFalse();
    }

    [Fact]
    public void VerifySignature_ReturnsFalse_ForAMalformedSignature()
    {
        var sender = NodeKeyPair.Generate();

        OnionAddress.VerifySignature(sender.Address, Payload, []).ShouldBeFalse();
        OnionAddress.VerifySignature(sender.Address, Payload, [1, 2, 3]).ShouldBeFalse();
    }
}
