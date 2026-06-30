using Personix.Environment.Simulation;

namespace Personix.Environment.Tests.Simulation;

/// <summary>
/// The default tick-id source mints UUIDv7 values: unique across runs (so logs from different test
/// runs never collide) and chronologically sortable (the time prefix lets you order ticks and their
/// data by creation). Chronology itself is a property of the UUIDv7 standard and the runtime — here
/// we only assert that we are emitting v7 and that the values are distinct.
/// </summary>
public sealed class Version7TickIdSourceTests
{
    [Fact]
    public void Next_ReturnsAVersion7Guid()
    {
        var source = new Version7TickIdSource();

        source.Next().Version.ShouldBe(7);
    }

    [Fact]
    public void Next_ReturnsDistinctValues()
    {
        var source = new Version7TickIdSource();

        var ids = Enumerable.Range(0, 100).Select(_ => source.Next()).ToList();

        ids.Distinct().Count().ShouldBe(100);
    }
}
