namespace KeyGate.Core.Services;

/// <summary>Who is behind the current request.</summary>
public interface ICurrentActor
{
    Guid? UserId { get; }

    string? IpAddress { get; }
}
