namespace Personix.Environment.Api;

/// <summary>Outcome of handling one inbound packet through the API mediator.</summary>
internal sealed record ReceivePacketResult(bool Handled);
