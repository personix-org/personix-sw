using Personix.Environment.Simulation;

namespace Personix.Environment.Tests.Simulation;

/// <summary>
/// The clock is just the simulation's heartbeat — a logical tick counter that drives nothing on its
/// own. On every <see cref="SimulationClock.AdvanceAsync"/> it bumps the tick and invokes a single
/// step, which is where the real work (real-world bridge, then the network) happens. There is no
/// central calendar: scheduling lives in the nodes themselves, latency comes from the simulated
/// network. The clock only keeps the timeline moving.
/// </summary>
public sealed class SimulationClockTests
{
    [Fact]
    public void NewClock_StartsAtTickZero()
    {
        var clock = new SimulationClock(new RecordingStep());

        clock.CurrentTick.ShouldBe(0);
    }

    [Fact]
    public async Task AdvanceAsync_IncrementsCurrentTickByOne()
    {
        var clock = new SimulationClock(new RecordingStep());

        await clock.AdvanceAsync();
        clock.CurrentTick.ShouldBe(1);

        await clock.AdvanceAsync();
        clock.CurrentTick.ShouldBe(2);
    }

    [Fact]
    public async Task AdvanceAsync_InvokesTheStepOnceWithTheCurrentTick()
    {
        var step = new RecordingStep();
        var clock = new SimulationClock(step);

        await clock.AdvanceAsync();

        step.Ticks.ShouldBe([1]);
    }

    [Fact]
    public async Task AdvanceAsync_InvokesTheStepEveryTick_InIncreasingOrder()
    {
        var step = new RecordingStep();
        var clock = new SimulationClock(step);

        await clock.AdvanceAsync();
        await clock.AdvanceAsync();
        await clock.AdvanceAsync();

        step.Ticks.ShouldBe([1, 2, 3]);
    }

    [Fact]
    public async Task AdvanceAsync_IncrementsTheTickBeforeInvokingTheStep()
    {
        long tickSeenByStep = -1;
        var step = new RecordingStep();
        var clock = new SimulationClock(step);
        step.OnExecute = tick =>
        {
            // Inside the step, the clock already reports the tick it was handed.
            tickSeenByStep = clock.CurrentTick;
            return Task.CompletedTask;
        };

        await clock.AdvanceAsync();

        tickSeenByStep.ShouldBe(1);
        step.Ticks.ShouldBe([1]);
    }

    [Fact]
    public async Task AdvanceAsync_PropagatesAnExceptionFromTheStep()
    {
        var step = new RecordingStep
        {
            OnExecute = _ => throw new InvalidOperationException("boom"),
        };
        var clock = new SimulationClock(step);

        await Should.ThrowAsync<InvalidOperationException>(() => clock.AdvanceAsync());

        // The tick was already advanced before the step ran, so time does not rewind on failure.
        clock.CurrentTick.ShouldBe(1);
    }

    /// <summary>Test double: records the ticks it was driven on, with an optional hook per tick.</summary>
    private sealed class RecordingStep : ISimulationStep
    {
        public List<long> Ticks { get; } = [];

        public Func<long, Task>? OnExecute { get; set; }

        public Task ExecuteAsync(long tick, CancellationToken cancellationToken)
        {
            Ticks.Add(tick);
            return OnExecute?.Invoke(tick) ?? Task.CompletedTask;
        }
    }
}
