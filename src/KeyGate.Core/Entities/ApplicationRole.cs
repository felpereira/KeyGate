namespace KeyGate.Core.Entities;

public class ApplicationRole : BaseEntity
{
    public required Guid ApplicationId { get; set; }

    public required string Name { get; set; }

    public required string NormalizedName { get; set; }
}
