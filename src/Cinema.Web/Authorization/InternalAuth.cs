namespace Cinema.Web.Authorization;

public static class InternalAuth
{
    public const string Scheme = "InternalDesktop";
    public const string Policy = "InternalOnly";
    public const string CredentialVersionClaim = "credential_version";
    public const string MustChangePasswordClaim = "must_change_password";
}
