using Org.BouncyCastle.Crypto.Generators;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Org.BouncyCastle.Security;
using Personix.Domain.Models;

namespace Personix.Networking.Addressing;

/// <summary>
/// A node's ed25519 identity — the private key it signs with, and the <see cref="Address"/> that key
/// produces. In Tor terms this is the hidden service key: whoever holds it IS that <c>.onion</c>, and
/// nobody else can ever be.
/// <para>
/// The private key never leaves this object. Signing is a method rather than a getter on purpose — callers
/// get the ability to sign, never the material to sign with, so a leak has to be written deliberately
/// rather than by accident.
/// </para>
/// <para>
/// The same type serves production and the simulation, deliberately. Real ed25519 in tests costs tens of
/// microseconds per operation, and that is a cheaper price than a fake signer that verifies differently
/// than production does — a test that passes against a fake proves nothing about the real thing.
/// </para>
/// <para>
/// TODO(persistence): in production this is loaded from the OnionGateway's key, not generated per process —
/// a node that regenerates its key becomes a different node, losing its address, its reputation, and every
/// peer that knew it. See OnionGateway's HiddenServiceKeyDir / PrivateKey options.
/// </para>
/// </summary>
public sealed class NodeKeyPair
{
    private readonly Ed25519PrivateKeyParameters _privateKey;

    private NodeKeyPair(Ed25519PrivateKeyParameters privateKey)
    {
        _privateKey = privateKey;
        PublicKey = privateKey.GeneratePublicKey().GetEncoded();
        Address = OnionAddress.FromPublicKey(PublicKey);
    }

    /// <summary>The address derived from this key — what other nodes know this node as.</summary>
    public NodeAddressModel Address { get; }

    /// <summary>The public half, the same bytes the <see cref="Address"/> encodes.</summary>
    public byte[] PublicKey { get; }

    /// <summary>Generates a fresh identity. Every call yields a different node.</summary>
    public static NodeKeyPair Generate()
    {
        var generator = new Ed25519KeyPairGenerator();
        generator.Init(new Ed25519KeyGenerationParameters(new SecureRandom()));
        return new NodeKeyPair((Ed25519PrivateKeyParameters)generator.GenerateKeyPair().Private);
    }

    /// <summary>
    /// Signs a payload, so a recipient can prove it came from <see cref="Address"/>. Verified on the far
    /// side by <see cref="OnionAddress.VerifySignature"/> using nothing but that address.
    /// <para>
    /// Sign the bytes that will travel, exactly as they will travel — padding and all. Signing before
    /// padding would leave the padding unsigned and therefore free for anyone in the middle to reshape.
    /// </para>
    /// </summary>
    public byte[] Sign(byte[] payload)
    {
        var signer = new Ed25519Signer();
        signer.Init(true, _privateKey);
        signer.BlockUpdate(payload, 0, payload.Length);
        return signer.GenerateSignature();
    }
}
