using OpenIddict.EntityFrameworkCore.Models;

namespace KeyGate.Core.Entities;

/// <summary>An OAuth client of an <see cref="Application"/> ("application" in OpenIddict's vocabulary).</summary>
public class KeyGateClient : OpenIddictEntityFrameworkCoreApplication<Guid, KeyGateAuthorization, KeyGateToken>
{
    public KeyGateClient()
    {
        Id = Guid.CreateVersion7();
    }

    public Guid ApplicationId { get; set; }

    public bool IsDisabled { get; set; }
}

public class KeyGateAuthorization : OpenIddictEntityFrameworkCoreAuthorization<Guid, KeyGateClient, KeyGateToken>
{
    public KeyGateAuthorization()
    {
        Id = Guid.CreateVersion7();
    }
}

public class KeyGateScope : OpenIddictEntityFrameworkCoreScope<Guid>
{
    public KeyGateScope()
    {
        Id = Guid.CreateVersion7();
    }
}

public class KeyGateToken : OpenIddictEntityFrameworkCoreToken<Guid, KeyGateClient, KeyGateAuthorization>
{
    public KeyGateToken()
    {
        Id = Guid.CreateVersion7();
    }
}
