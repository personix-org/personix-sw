using Personix.Environment.Simulation;

namespace Personix.Environment.Tests.Simulation;

/// <summary>
/// The clock is the simulation's heartbeat — a logical tick counter that drives nothing on its own.
/// On every <see cref="SimulationClock.AdvanceAsync"/> it bumps the tick, mints a fresh tick id from
/// the injected source, and hands a <see cref="TickContext"/> to a single step (where real work
/// happens). The tick number is deterministic; the tick id is a correlation label for logs.
/// </summary>
public sealed class SimulationClockTests
{
    [Fact]
    public void NewClock_StartsAtTickZero()
    {
        var clock = new SimulationClock(new RecordingStep(), new StubTickIdSource());

        clock.CurrentTick.ShouldBe(0);
    }

    [Fact]
    public async Task AdvanceAsync_IncrementsCurrentTickByOne()
    {
        var clock = new SimulationClock(new RecordingStep(), new StubTickIdSource());

        await clock.AdvanceAsync();
        clock.CurrentTick.ShouldBe(1);

        await clock.AdvanceAsync();
        clock.CurrentTick.ShouldBe(2);
    }

    [Fact]
    public async Task AdvanceAsync_HandsTheStepAContext_WithTheCurrentTickAndIdFromTheSource()
    {
        var id1 = Guid.CreateVersion7();
        var id2 = Guid.CreateVersion7();
        var step = new RecordingStep();
        var clock = new SimulationClock(step, new StubTickIdSource(id1, id2));

        await clock.AdvanceAsync();
        await clock.AdvanceAsync();

        step.Ticks.ShouldBe([new TickContext(1, id1), new TickContext(2, id2)]);
    }

    [Fact]
    public async Task AdvanceAsync_InvokesTheStepEveryTick_InIncreasingTickOrder()
    {
        var step = new RecordingStep();
        var clock = new SimulationClock(step, new StubTickIdSource(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()));

        await clock.AdvanceAsync();
        await clock.AdvanceAsync();
        await clock.AdvanceAsync();

        step.Ticks.Select(context => context.Tick).ShouldBe([1, 2, 3]);
    }

    [Fact]
    public async Task AdvanceAsync_IncrementsTheTickBeforeInvokingTheStep()
    {
        long tickSeenByStep = -1;
        var step = new RecordingStep();
        var clock = new SimulationClock(step, new StubTickIdSource(Guid.NewGuid()));
        step.OnExecute = context =>
        {
            // Inside the step, the clock already reports the tick the context carries.
            tickSeenByStep = clock.CurrentTick;
            return Task.CompletedTask;
        };

        await clock.AdvanceAsync();

        tickSeenByStep.ShouldBe(1);
        step.Ticks.Single().Tick.ShouldBe(1);
    }

    [Fact]
    public async Task AdvanceAsync_PropagatesAnExceptionFromTheStep()
    {
        var step = new RecordingStep
        {
            OnExecute = _ => throw new InvalidOperationException("boom"),
        };
        var clock = new SimulationClock(step, new StubTickIdSource(Guid.NewGuid()));

        await Should.ThrowAsync<InvalidOperationException>(() => clock.AdvanceAsync());

        // The tick was already advanced before the step ran, so time does not rewind on failure.
        clock.CurrentTick.ShouldBe(1);
    }

    /// <summary>Test double: records the contexts it was driven on, with an optional hook per tick.</summary>
    private sealed class RecordingStep : ISimulationStep
    {
        public List<TickContext> Ticks { get; } = [];

        public Func<TickContext, Task>? OnExecute { get; set; }

        public Task ExecuteAsync(TickContext tick, CancellationToken cancellationToken)
        {
            Ticks.Add(tick);
            return OnExecute?.Invoke(tick) ?? Task.CompletedTask;
        }
    }

    /// <summary>
    /// Test double: hands out the supplied ids in order (so a test can assert exact tick ids), and
    /// once they run out — or when none were supplied — keeps minting fresh ones so it never starves.
    /// </summary>
    private sealed class StubTickIdSource(params Guid[] ids) : ITickIdSource
    {
        private int _index;

        public Guid Next() => _index < ids.Length ? ids[_index++] : Guid.CreateVersion7();
    }
}
