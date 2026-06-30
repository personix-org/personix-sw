namespace Personix.Environment.Simulation;

/// <summary>
/// One step of the simulation, run by the <see cref="SimulationClock"/> on every tick. An
/// implementation orchestrates the tick in order: first the real-world bridge (external stimuli,
/// scenario input), then the network (each registered node gets its turn). The clock owns the
/// timeline; the step owns what actually happens on it.
/// </summary>
internal interface ISimulationStep
{
    /// <summary>Run the work due on <paramref name="tick"/> (carries the tick number and its log id).</summary>
    Task ExecuteAsync(TickContext tick, CancellationToken cancellationToken);
}
