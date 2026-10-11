using Game.Database.Users;
using Microsoft.EntityFrameworkCore;

namespace Game.Server.Players.Authentication;

public sealed class LoginAuthenticator(UserDbContext database, TimeProvider clock)
{
    public async Task<bool> AuthenticateAsync(int playerId, string? key, CancellationToken cancellationToken)
    {
        if (playerId <= 0)
        {
            return false;
        }

        if (key is not { Length: 32 } || !key.All(char.IsAsciiHexDigit))
        {
            return false;
        }

        var keyHash = key.ToLowerInvariant();
        var now = clock.GetUtcNow().UtcDateTime;

        var consumed = await database.LoginSessions
            .Where(session => session.PlayerId == playerId && session.KeyHash == keyHash && session.ExpiresAt > now)
            .ExecuteDeleteAsync(cancellationToken);

        return consumed == 1;
    }
}
