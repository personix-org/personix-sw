using Personix.Domain.Models;
using Personix.Networking.Packets;

namespace Personix.Networking.Serialization;

/// <summary>
/// What actually crosses the wire: a signed, padded <see cref="PacketEnvelope"/> plus the two things the
/// recipient needs before it may look inside. The envelope itself is already bytes here — opaque, padded
/// to a constant size, and covered by the signature.
/// <para>
/// <see cref="From"/> sits outside in the clear, and it has to: verifying the signature needs the sender's
/// public key, a Tor v3 <c>.onion</c> address IS that key, and the copy inside the envelope cannot be read
/// until the signature it is protected by has been checked. So the outer <see cref="From"/> is an unproven
/// claim used to pick a key, the inner one is signed — and the receiver must confirm they match, or drop
/// the packet. An attacker who edits the outer one only makes the signature fail.
/// </para>
/// <para>
/// Not here yet, on purpose: an <c>Encrypted</c> flag. A direct <c>.onion</c>-to-<c>.onion</c> hop is
/// already end-to-end encrypted by Tor, so application-level encryption would duplicate it and the flag
/// would read <c>false</c> forever. It arrives when a relay does — when there is a middleman who must
/// carry a payload it may not read, the flag will finally have something to say.
/// </para>
/// </summary>
public sealed record SerializedData
{
    /// <summary>
    /// The sender's address, in the clear — the key the signature is verified against. An unproven claim
    /// until <see cref="Signature"/> checks out against it.
    /// </summary>
    public required NodeAddressModel From { get; init; }

    /// <summary>Signature over <see cref="Payload"/>, made by the private key behind <see cref="From"/>.</summary>
    public required byte[] Signature { get; init; }

    /// <summary>
    /// The serialized envelope, padded to a constant size. Signed as it stands — padding included — so an
    /// attacker cannot reshape the padding of a packet someone else signed.
    /// </summary>
    public required byte[] Payload { get; init; }
}
