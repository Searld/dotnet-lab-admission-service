namespace AdmissionService.UserService.Entities;

public class RefreshToken
{
    public Guid Id { get; set; }
    
    public Guid UserId { get; set; }
    
    public required string Token { get; set; }
    
    public DateTime ExpiresAt { get; set; }
    
    public DateTime CreatedAt { get; set; }
    
    public DateTime? RevokedAt { get; private set; }
    
    public string? RevokeReason { get; private set; }
    
    public bool IsRevoked => RevokedAt.HasValue;
    
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    
    public bool IsValid => !IsRevoked && !IsExpired;
    
    public User? User { get; set; }
    
    public void Revoke(DateTime revokedAt, string reason)
    {
        RevokedAt = revokedAt;
        RevokeReason = reason;
    }

    public RefreshToken()
    {
        Id = Guid.NewGuid();
        CreatedAt = DateTime.UtcNow;
    }
}
