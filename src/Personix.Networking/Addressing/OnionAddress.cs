using System.Text;
using Org.BouncyCastle.Crypto.Digests;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using Personix.Domain.Models;

namespace Personix.Networking.Addressing;

/// <summary>
/// The Tor v3 address format — and, because of what that format is, the node's whole identity story. An
/// address is not a name pointing at a key, it IS the key:
/// <code>
/// onion_address = base32(PUBKEY | CHECKSUM | VERSION) + ".onion"
/// CHECKSUM      = SHA3_256(".onion checksum" | PUBKEY | VERSION)[:2]
/// </code>
/// So verifying a packet needs nothing but its <c>From</c> header — no directory, no lookup, no trusted
/// third party. Derivation only runs one way: an address can be computed from a key, never invented, since
/// its checksum has to match the key it carries.
/// <para>
/// Lives in the wire contract because the address travels on the wire and both sides must read it
/// identically. Uses BouncyCastle: .NET has no Ed25519 API yet, and <c>SHA3_256.IsSupported</c> is false on
/// macOS — see the note in <c>Directory.Packages.props</c>.
/// </para>
/// <para>
/// TODO(security): none of this survives a quantum adversary, and the fix is not a drop-in. Post-quantum
/// signature keys are far too large to encode into an address (ML-DSA-44 is 1312 bytes against ed25519's
/// 32), so a PQ migration means addresses stop BEING keys and start being hashes of keys — at which point
/// verification needs the key fetched from somewhere. Keep that derivation behind this class, so the day
/// it becomes a lookup, this is the only file that learns about it. Tor's own PQ work (proposal #269)
/// starts with the handshake and leaves signatures alone, for the same reason: harvest-now-decrypt-later
/// threatens key exchange, not authentication.
/// </para>
/// </summary>
public static class OnionAddress
{
    /// <summary>Length of the base32 part, without the suffix — 56 characters for every valid v3 address.</summary>
    public const int AddressLength = 56;

    /// <summary>Length of an ed25519 public key, which is what an address encodes.</summary>
    public const int PublicKeyLength = 32;

    private const int ChecksumLength = 2;
    private const byte AddressVersion = 0x03;
    private const string Suffix = ".onion";
    private const string ChecksumPrefix = ".onion checksum";

    /// <summary>RFC 4648 base32, lowercase. Tor addresses are lowercase and unpadded.</summary>
    private const string Base32Alphabet = "abcdefghijklmnopqrstuvwxyz234567";

    private const int RawLength = PublicKeyLength + ChecksumLength + 1;

    /// <summary>
    /// Derives the address a node with this public key answers on. The only way to obtain a valid address:
    /// no key, no address.
    /// </summary>
    public static NodeAddressModel FromPublicKey(ReadOnlySpan<byte> publicKey)
    {
        if (publicKey.Length != PublicKeyLength)
            throw new ArgumentException(
                $"An ed25519 public key is {PublicKeyLength} bytes, got {publicKey.Length}.", nameof(publicKey));

        Span<byte> raw = stackalloc byte[RawLength];
        publicKey.CopyTo(raw);
        Checksum(publicKey).CopyTo(raw[PublicKeyLength..]);
        raw[^1] = AddressVersion;

        return new NodeAddressModel(Base32Encode(raw) + Suffix);
    }

    /// <summary>
    /// Recovers the public key an address encodes, provided the address really was derived from one.
    /// Returns false rather than throwing: this runs on <c>From</c> headers written by nodes we do not
    /// trust, so a malformed address is an ordinary Tuesday, not an exceptional event.
    /// </summary>
    public static bool TryGetPublicKey(NodeAddressModel address, out byte[] publicKey)
    {
        publicKey = [];

        var text = address.Address;
        if (text.Length != AddressLength + Suffix.Length || !text.EndsWith(Suffix, StringComparison.Ordinal))
            return false;

        Span<byte> raw = stackalloc byte[RawLength];
        if (!TryBase32Decode(text.AsSpan(0, AddressLength), raw))
            return false;

        if (raw[^1] != AddressVersion)
            return false;

        var key = raw[..PublicKeyLength];
        // The checksum binds the address to its key. Recomputing it is what makes an address unforgeable:
        // change a character of the key and the checksum no longer follows from it.
        if (!Checksum(key).AsSpan().SequenceEqual(raw.Slice(PublicKeyLength, ChecksumLength)))
            return false;

        publicKey = key.ToArray();
        return true;
    }

    /// <summary>True when the address was genuinely derived from an ed25519 key — shape, version and checksum.</summary>
    public static bool IsValid(NodeAddressModel address) => TryGetPublicKey(address, out _);

    /// <summary>
    /// Verifies that the holder of <paramref name="from"/>'s private key signed <paramref name="payload"/>.
    /// This is the step Tor cannot do for us: it authenticates the node you dial, never the node dialling
    /// you, so an inbound <c>From</c> means nothing until it survives this.
    /// <para>
    /// Any malformed input is a false, never an exception — every argument here came from a stranger.
    /// </para>
    /// </summary>
    public static bool VerifySignature(NodeAddressModel from, byte[] payload, byte[] signature)
    {
        if (!TryGetPublicKey(from, out var publicKey))
            return false;

        try
        {
            var verifier = new Ed25519Signer();
            verifier.Init(false, new Ed25519PublicKeyParameters(publicKey, 0));
            verifier.BlockUpdate(payload, 0, payload.Length);
            return verifier.VerifySignature(signature);
        }
        catch (Exception)
        {
            // BouncyCastle throws on a wrong-length signature. A stranger's malformed packet must not
            // become an exception at the receive boundary.
            return false;
        }
    }

    private static byte[] Checksum(ReadOnlySpan<byte> publicKey)
    {
        var digest = new Sha3Digest(256);
        var prefix = Encoding.ASCII.GetBytes(ChecksumPrefix);

        digest.BlockUpdate(prefix, 0, prefix.Length);
        digest.BlockUpdate(publicKey.ToArray(), 0, publicKey.Length);
        digest.Update(AddressVersion);

        var hash = new byte[digest.GetDigestSize()];
        digest.DoFinal(hash, 0);
        return hash[..ChecksumLength];
    }

    private static string Base32Encode(ReadOnlySpan<byte> data)
    {
        var result = new StringBuilder((data.Length * 8 + 4) / 5);
        int buffer = 0, bitsBuffered = 0;

        foreach (var b in data)
        {
            buffer = (buffer << 8) | b;
            bitsBuffered += 8;
            while (bitsBuffered >= 5)
            {
                bitsBuffered -= 5;
                result.Append(Base32Alphabet[(buffer >> bitsBuffered) & 31]);
            }
        }

        if (bitsBuffered > 0)
            result.Append(Base32Alphabet[(buffer << (5 - bitsBuffered)) & 31]);

        return result.ToString();
    }

    private static bool TryBase32Decode(ReadOnlySpan<char> text, Span<byte> output)
    {
        int buffer = 0, bitsBuffered = 0, written = 0;

        foreach (var c in text)
        {
            var value = Base32Alphabet.IndexOf(c);
            if (value < 0)
                return false;

            buffer = (buffer << 5) | value;
            bitsBuffered += 5;
            if (bitsBuffered < 8)
                continue;

            bitsBuffered -= 8;
            if (written >= output.Length)
                return false;
            output[written++] = (byte)((buffer >> bitsBuffered) & 0xFF);
        }

        return written == output.Length;
    }
}
