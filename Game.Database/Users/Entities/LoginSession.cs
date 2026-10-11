namespace Game.Database.Users.Entities;

public sealed class LoginSession
{
    public int PlayerId { get; set; }

    public Player Player { get; set; } = null!;

    public string KeyHash { get; set; } = "";

    public DateTime IssuedAt { get; set; }

    public DateTime ExpiresAt { get; set; }
}
