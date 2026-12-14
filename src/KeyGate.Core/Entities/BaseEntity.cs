namespace KeyGate.Core.Entities;

/// <summary>Base of the entities KeyGate owns. Users and clients belong to Identity and OpenIddict.</summary>
public abstract class BaseEntity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
}
