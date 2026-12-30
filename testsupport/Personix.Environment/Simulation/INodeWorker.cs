namespace Personix.Environment.Simulation;

/// <summary>
/// A node's background worker in the simulation — the tick-driven counterpart of a production
/// <c>BackgroundService</c>. On each tick the orchestration runs every node's workers. This is the
/// seam a node uses to act on its own (send a reply it queued, generate cover traffic, retry) without
/// being driven by an inbound request. Registered per node in its own container.
/// </summary>
internal interface INodeWorker
{
    Task OnTickAsync(TickContext tick, CancellationToken cancellationToken);
}
