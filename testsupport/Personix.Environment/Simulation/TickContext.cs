namespace Personix.Environment.Simulation;

/// <summary>
/// What a single tick carries to the step that runs on it.
/// <para>
/// <paramref name="Tick"/> is the logical tick number — deterministic, monotonic, and the thing the
/// simulation runs on. <paramref name="Id"/> is a UUIDv7 correlation label for logs: unique across
/// runs (so different test runs never collide) and chronologically sortable. It is a pure
/// observability tag and must never feed back into simulation decisions, or its non-determinism
/// would leak into behaviour.
/// </para>
/// </summary>
internal sealed record TickContext(long Tick, Guid Id);
