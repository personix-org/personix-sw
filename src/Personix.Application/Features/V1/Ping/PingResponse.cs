namespace Personix.Application.Features.V1.Ping;

/// <summary>The echoed reply to a <see cref="PingRequest"/>. Scaffold only — see <see cref="PingRequest"/>.</summary>
public sealed record PingResponse(string Message);
