using Microsoft.EntityFrameworkCore;

namespace Game.Database.Contexts;

public sealed class SqlServerGameDbContext(DbContextOptions<SqlServerGameDbContext> options) : GameDbContext(options);
