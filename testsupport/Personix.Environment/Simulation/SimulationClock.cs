namespace Personix.Environment.Simulation;

/// <summary>
/// The heartbeat of the simulation. Time is logical — a monotonically increasing tick counter,
/// fully decoupled from wall-clock — so a run is reproducible and may take as long as it takes on a
/// slow machine. The clock schedules nothing itself: on every <see cref="AdvanceAsync"/> it bumps
/// the tick, mints a tick id, and runs a single <see cref="ISimulationStep"/> with the resulting
/// <see cref="TickContext"/>. Scheduling lives in the nodes, latency comes from the simulated
/// network; the clock just keeps the timeline moving.
/// </summary>
internal sealed class SimulationClock(ISimulationStep step, ITickIdSource tickIds)
{
    /// <summary>The current logical tick. Starts at 0 (before the first <see cref="AdvanceAsync"/>).</summary>
    public long CurrentTick { get; private set; }

    /// <summary>
    /// Advance logical time by one tick and run the step for it. The tick is bumped before the step
    /// runs, so the step (and anything it drives) observes the tick it was handed via the
    /// <see cref="TickContext"/> and <see cref="CurrentTick"/>.
    /// </summary>
    public Task AdvanceAsync(CancellationToken cancellationToken = default)
    {
        CurrentTick++;
        var context = new TickContext(CurrentTick, tickIds.Next());
        return step.ExecuteAsync(context, cancellationToken);
    }
}
