using Microsoft.EntityFrameworkCore;

namespace Game.Database.Configuration;

// Pomelo's ServerVersion.AutoDetect(connectionString) opens a real connection to ask the server
// its version - fine for a one-off CLI command, wrong for DbContext registration (which must stay
// connection-free until the first query, same as the SQL Server side) and wrong for design-time
// migration generation (which may run with no MySQL server reachable at all). A fixed baseline
// version sidesteps both: it only affects which SQL dialect features EF Core assumes are
// available, not whether it can find a server.
public static class MySqlServerVersionPolicy
{
    public static readonly ServerVersion Default = new MySqlServerVersion(new Version(8, 0, 0));
}
