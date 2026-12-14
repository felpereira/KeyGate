namespace KeyGate.Core.Settings;

/// <summary>The `KeyGate` configuration section. Every default can be overridden.</summary>
public class KeyGateOptions
{
    public const string SectionName = "KeyGate";

    /// <summary>Public URL of the service. Required outside Development.</summary>
    public Uri? Issuer { get; set; }

    public TimeSpan AccessTokenLifetime { get; set; } = TimeSpan.FromMinutes(10);

    public TimeSpan RefreshTokenLifetime { get; set; } = TimeSpan.FromDays(14);

    /// <summary>Counted from the sign-in that started the chain of refresh tokens.</summary>
    public TimeSpan RefreshTokenMaximumLifetime { get; set; } = TimeSpan.FromDays(30);

    public TimeSpan RefreshTokenReuseLeeway { get; set; } = TimeSpan.FromSeconds(30);

    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromHours(8);

    public int MaxFailedSignInAttempts { get; set; } = 5;

    public TimeSpan LockoutDuration { get; set; } = TimeSpan.FromMinutes(15);

    public int SignInAttemptsPerMinute { get; set; } = 10;

    public int MinimumPasswordLength { get; set; } = 12;

    public CertificateSettings Certificates { get; set; } = new();

    public string[] TrustedProxies { get; set; } = [];

    public SeedSettings Seed { get; set; } = new();
}

/// <summary>The first administrator and administrative client, created only while there is none.</summary>
public class SeedSettings
{
    public SeedAdmin Admin { get; set; } = new();

    public SeedClient Client { get; set; } = new();
}

public class SeedAdmin
{
    public string? Email { get; set; }

    public string? DisplayName { get; set; }

    /// <summary>Temporary: it must be replaced on the first sign-in.</summary>
    public string? Password { get; set; }
}

public class SeedClient
{
    public string ClientId { get; set; } = "keygate-admin";

    public string[] RedirectUris { get; set; } = [];
}

public class CertificateSettings
{
    /// <summary>Several entries allow rotating with an overlap.</summary>
    public CertificateFile[] Signing { get; set; } = [];

    public CertificateFile[] Encryption { get; set; } = [];

    public CertificateFile[] DataProtection { get; set; } = [];
}

public class CertificateFile
{
    public string Path { get; set; } = "";

    public string? Password { get; set; }
}
