using Microsoft.EntityFrameworkCore;

namespace Game.Database.Contexts;

public sealed class MySqlGameDbContext(DbContextOptions<MySqlGameDbContext> options) : GameDbContext(options);
