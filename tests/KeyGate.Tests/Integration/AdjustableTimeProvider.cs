namespace KeyGate.Tests.Integration;

/// <summary>The real clock, moved forward on demand.</summary>
internal sealed class AdjustableTimeProvider : TimeProvider
{
    private TimeSpan _offset;

    public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + _offset;

    public void Advance(TimeSpan duration) => _offset += duration;
}
