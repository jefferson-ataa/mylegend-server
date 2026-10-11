using Game.Database.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Game.Server.Players.Authentication;

public sealed class LoginAuthenticator(
    UserDbContext database,
    AuthenticationSettings settings,
    TimeProvider clock,
    ILogger<LoginAuthenticator> logger)
{
    public async Task<bool> AuthenticateAsync(int playerId, string? key, CancellationToken cancellationToken)
    {
        if (playerId <= 0)
        {
            return false;
        }

        if (settings.TrustLogin)
        {
            var exists = await database.Players.AnyAsync(player => player.Id == playerId, cancellationToken);

            if (exists)
            {
                logger.LogWarning("[DEV_TRUST_LOGIN] Accepted player {PlayerId} without checking its login key", playerId);
            }

            return exists;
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
