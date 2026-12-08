namespace Cinema.Web.Authorization;

public static class CustomerAuth
{
    public const string Scheme = "CinemaCustomerCookie";
    public const string Policy = "CustomerWeb";
    public const string MemberIdClaim = "cinema:member_id";
    public const string MemberCodeClaim = "cinema:member_code";
    public const string AuthRateLimitPolicy = "CustomerAuthRateLimit";
}
