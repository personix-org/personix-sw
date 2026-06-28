namespace Personix.Domain.Models;

/// <summary>
/// A node's address in the network — a Tor v3 onion address.
/// <para>
/// In Tor v3 the <c>.onion</c> address is derived from the node's ed25519 public key, which
/// makes it self-certifying: the address itself proves which node it belongs to. That is why
/// it belongs in the domain as the stable identity of a peer ("who we are talking to") and is
/// persisted as such — it is not a mere routing endpoint. The transport port
/// (<c>ITransport</c>) is what resolves this address into an actual onion connection, so the
/// domain stays unaware of Tor specifics and a second transport could be added without
/// touching it.
/// </para>
/// </summary>
/// <param name="Address">The Tor v3 <c>.onion</c> address, without scheme (e.g. "abcd...wxyz.onion").</param>
public sealed record NodeAddressModel(string Address);