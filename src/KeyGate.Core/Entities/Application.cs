namespace KeyGate.Core.Entities;

/// <summary>A product. Its key is the audience and scope of its API.</summary>
public class Application : BaseEntity
{
    public const string ReservedKey = "keygate";
    public const string AdminRoleName = "admin";

    public required string Key { get; set; }

    public required string Name { get; set; }

    public bool IsDisabled { get; set; }

    /// <summary>Concurrency token, swapped to serialize operations that guard the administrators.</summary>
    public Guid Version { get; set; } = Guid.NewGuid();

    public DateTime CreatedAtUtc { get; set; }
}
