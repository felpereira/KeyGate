namespace KeyGate.Core.Services;

public static class TokenClaims
{
    /// <summary>Kept inside codes and refresh tokens only; never written to access or ID tokens.</summary>
    public const string SecurityStamp = "keygate_stamp";
}
