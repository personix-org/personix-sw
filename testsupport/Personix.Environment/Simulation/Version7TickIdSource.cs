namespace Personix.Environment.Simulation;

/// <summary>
/// Default <see cref="ITickIdSource"/>: UUIDv7. The version-7 layout carries a real-time prefix, so
/// ids are unique across runs and sort chronologically — exactly what a log correlation key wants.
/// Real time is fine here precisely because the tick id is observability only, never simulation input.
/// </summary>
internal sealed class Version7TickIdSource : ITickIdSource
{
    public Guid Next() => Guid.CreateVersion7();
}
