namespace Personix.Environment.Simulation;

/// <summary>
/// Mints the correlation id stamped onto each tick. Injected so tests can hand out predictable ids
/// and assert exactly which tick got which; production uses <see cref="Version7TickIdSource"/>.
/// </summary>
internal interface ITickIdSource
{
    /// <summary>Produce the id for the next tick.</summary>
    Guid Next();
}
