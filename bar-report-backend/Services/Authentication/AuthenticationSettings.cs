namespace bar_report_backend.Services.Authentication;

public static class AuthenticationSettings
{
    public const string CookieName = "bag_report.auth";
    public const string StampClaim = "bag_report.security_stamp";
    public const string CsrfHeader = "X-CSRF-TOKEN";
    public const string LoginLimiter = "login";
}
