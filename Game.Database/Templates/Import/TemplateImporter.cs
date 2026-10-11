using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Game.Database.Templates.Import;

public sealed class TemplateImporter(TemplateDbContext context, ILogger<TemplateImporter> logger)
{
    public async Task<IReadOnlyDictionary<TemplateTable, int>> ImportAsync(string directory, CancellationToken cancellationToken)
    {
        var factory = new TemplateRowFactory(context.Model);
        var rows = TemplateTables.All.ToDictionary(table => table, _ => new List<object>());

        foreach (var record in TempInfoReader.ReadDirectory(directory))
        {
            var tableRows = rows[factory.Table(record)];

            tableRows.Add(factory.Create(record, tableRows.Count + 1));
        }

        logger.LogInformation("Read {RowCount} template rows from {Directory}", rows.Values.Sum(list => list.Count), directory);

        context.ChangeTracker.AutoDetectChangesEnabled = false;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        foreach (var table in TemplateTables.All)
        {
            var tableName = context.Model.FindEntityType(table.EntityType)!.GetTableName()!;

            await DeleteAllAsync(table.EntityType, cancellationToken);

            context.AddRange(rows[table]);
            await context.SaveChangesAsync(cancellationToken);
            context.ChangeTracker.Clear();

            logger.LogDebug("Imported {RowCount} rows into {Table}", rows[table].Count, tableName);
        }

        await transaction.CommitAsync(cancellationToken);

        return rows.ToDictionary(pair => pair.Key, pair => pair.Value.Count);
    }

    private Task<int> DeleteAllAsync(Type entityType, CancellationToken cancellationToken) =>
        (Task<int>)typeof(TemplateImporter)
            .GetMethod(nameof(DeleteAllOfAsync), BindingFlags.NonPublic | BindingFlags.Instance)!
            .MakeGenericMethod(entityType)
            .Invoke(this, [cancellationToken])!;

    private Task<int> DeleteAllOfAsync<TEntity>(CancellationToken cancellationToken)
        where TEntity : class =>
        context.Set<TEntity>().ExecuteDeleteAsync(cancellationToken);
}
