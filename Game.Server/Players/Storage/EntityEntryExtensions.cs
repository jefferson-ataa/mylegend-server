using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Game.Server.Players.Storage;

internal static class EntityEntryExtensions
{
    internal static EntityEntry<TEntity> Modified<TEntity>(this EntityEntry<TEntity> entry, params string[] properties)
        where TEntity : class
    {
        foreach (var property in properties)
        {
            entry.Property(property).IsModified = true;
        }

        return entry;
    }
}
