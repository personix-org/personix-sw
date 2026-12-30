using Personix.Application.Ports;
using Personix.Domain.Models;
using Personix.Networking.Addressing;

namespace Personix.Application.Identity;

/// <summary>
/// The plain <see cref="INodeIdentity"/> — a node holding its own ed25519 key pair. Not a DTO: it never
/// crosses a wire or an API boundary, it is the node's own identity, loaded once at startup (from the
/// gateway's hidden service key in production, generated per node in the simulation) and injected wherever
/// the node needs to know who it is. Registered as a singleton per node.
/// <para>
/// It takes the key pair rather than a bare address, because an address alone cannot sign — and an identity
/// that cannot sign is only a claim. Everything downstream (the <c>From</c> header, the outbound signature,
/// the recipient's verification) works precisely because the address and the signing key are the same
/// object and cannot drift apart.
/// </para>
/// </summary>
public sealed class NodeIdentity(NodeKeyPair keyPair) : INodeIdentity
{
    /// <summary>The address derived from this node's key.</summary>
    public NodeAddressModel Address => keyPair.Address;

    /// <summary>Signs as this node. See <see cref="INodeIdentity.Sign"/>.</summary>
    public byte[] Sign(byte[] payload) => keyPair.Sign(payload);
}
