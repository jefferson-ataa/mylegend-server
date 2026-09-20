using Microsoft.EntityFrameworkCore;

namespace Game.Database.Contexts;

// Shared data model, defined once regardless of which database engine is active - the two
// concrete subclasses (SqlServerGameDbContext, MySqlGameDbContext) only pick the provider. No
// DbSet<T> yet: this is bootstrap-only, the first real entity (Player/Account) is designed as a
// separate step, see the plan.
public abstract class GameDbContext(DbContextOptions options) : DbContext(options);
