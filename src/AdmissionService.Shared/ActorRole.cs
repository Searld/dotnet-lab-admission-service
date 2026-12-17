namespace AdmissionService.Shared;

public enum ActorRole
{
    Unknown,
    Applicant,
    Manager,
    HeadManager,
    Administrator
}

public static class ActorRoles
{
    public static ActorRole FromClaim(string role) => role switch
    {
        nameof(ActorRole.Applicant) => ActorRole.Applicant,
        nameof(ActorRole.Manager) => ActorRole.Manager,
        nameof(ActorRole.HeadManager) => ActorRole.HeadManager,
        nameof(ActorRole.Administrator) => ActorRole.Administrator,
        _ => ActorRole.Unknown
    };
}
