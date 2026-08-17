namespace LegalAI.Application.Common.Authorization;

public static class AuthorizationPolicies
{
    public const string ClientOnly = "ClientOnly";
    public const string LawyerOnly = "LawyerOnly";
    public const string AdminOnly = "AdminOnly";
    public const string ApprovedLawyer = "ApprovedLawyer";
}
