using Personix.Domain.Models;
using Personix.Networking.Addressing;

namespace Personix.Application.Tests.Networking;

/// <summary>
/// The address is the key. A Tor v3 <c>.onion</c> address is its node's ed25519 public key, encoded with a
/// checksum — which is why a node can prove who it is with nothing but its address, and why an address
/// cannot be invented: producing a valid one means holding the key it was derived from.
/// <para>
/// These tests pin exactly that, because the whole trust model rests on it: derive an address from a key,
/// get the key back out of the address, and reject anything that was not derived that way.
/// </para>
/// </summary>
public sealed class OnionAddressTests
{
    [Fact]
    public void FromPublicKey_ProducesTheRealTorShape()
    {
        var address = NodeKeyPair.Generate().Address;

        // base32(32B key + 2B checksum + 1B version) = 56 chars, then ".onion" — the shape a real client
        // would accept. A 16-char stand-in like "aaaa....onion" is not an address, it just looks like one.
        address.Address.ShouldEndWith(".onion");
        address.Address.Length.ShouldBe(OnionAddress.AddressLength + ".onion".Length);
        OnionAddress.IsValid(address).ShouldBeTrue();
    }

    [Fact]
    public void Address_CarriesThePublicKey_SoTheKeyComesBackOut()
    {
        var keyPair = NodeKeyPair.Generate();

        OnionAddress.TryGetPublicKey(keyPair.Address, out var recovered).ShouldBeTrue();

        // This is what makes verification possible with nothing but a From header: no lookup, no registry.
        recovered.ShouldBe(keyPair.PublicKey);
    }

    [Fact]
    public void GeneratedAddresses_AreDistinct()
    {
        NodeKeyPair.Generate().Address.ShouldNotBe(NodeKeyPair.Generate().Address);
    }

    [Fact]
    public void IsValid_RejectsAnAddressWhoseChecksumWasNotDerivedFromItsKey()
    {
        var valid = NodeKeyPair.Generate().Address.Address;
        // Flip one character of the key portion. The checksum no longer matches the key it precedes, which
        // is exactly what an attacker editing a From header produces.
        var firstChar = valid[0] == 'a' ? 'b' : 'a';
        var tampered = new NodeAddressModel(firstChar + valid[1..]);

        OnionAddress.IsValid(tampered).ShouldBeFalse();
    }

    [Theory]
    [InlineData("self.onion")]                  // the placeholders used across the tests today
    [InlineData("aaaaaaaaaaaaaaaa.onion")]
    [InlineData("")]
    [InlineData("notanonionaddress")]
    [InlineData(".onion")]
    public void IsValid_RejectsAnythingNotDerivedFromAKey(string candidate)
    {
        OnionAddress.IsValid(new NodeAddressModel(candidate)).ShouldBeFalse();
    }

    [Fact]
    public void TryGetPublicKey_FailsForAnInvalidAddress_RatherThanThrowing()
    {
        // This runs on input from an untrusted node, so a malformed address is an expected event.
        OnionAddress.TryGetPublicKey(new NodeAddressModel("self.onion"), out var key).ShouldBeFalse();
        key.ShouldBeEmpty();
    }
}
