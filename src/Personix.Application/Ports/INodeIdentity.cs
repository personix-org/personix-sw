using Personix.Domain.Models;

namespace Personix.Application.Ports;

/// <summary>
/// This node's own identity — the <c>.onion</c> it answers on, which is also its ed25519 public key, plus
/// the ability to sign as it. The node service stamps <see cref="Address"/> as the <c>From</c> of every
/// outbound packet, so the return path is always the node's real identity and can never be forged by
/// business code. In production it comes from the gateway's hidden service key; in the simulation each node
/// is generated with its own.
/// </summary>
public interface INodeIdentity
{
    /// <summary>The node's own address (its return path, and its public key).</summary>
    NodeAddressModel Address { get; }

    /// <summary>
    /// Signs a payload as this node, so a recipient can verify it really came from <see cref="Address"/>.
    /// This is the one thing Tor cannot do for us: it authenticates the node being dialled, never the node
    /// dialling, so without this a <c>From</c> header is just a claim anyone can type.
    /// <para>
    /// A method rather than a key getter, on purpose: callers get the ability to sign, never the material
    /// to sign with. The private key stays inside the implementation, so leaking it takes deliberate effort
    /// instead of an accident.
    /// </para>
    /// </summary>
    byte[] Sign(byte[] payload);
}
