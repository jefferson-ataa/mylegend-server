using System.Text;
using Game.Database.Templates.Newbie;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Game.Database.Templates.Import;

public sealed class NewbieImporter(TemplateDbContext context, ILogger<NewbieImporter> logger)
{
    public async Task<NewbieReader.Content> ImportAsync(string path, CancellationToken cancellationToken)
    {
        var content = NewbieReader.Read(await File.ReadAllTextAsync(path, Encoding.UTF8, cancellationToken));

        context.ChangeTracker.AutoDetectChangesEnabled = false;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        await context.Set<NewbiePreloadResource>().ExecuteDeleteAsync(cancellationToken);
        await context.Set<NewbiePreload>().ExecuteDeleteAsync(cancellationToken);
        await context.Set<NewbieNode>().ExecuteDeleteAsync(cancellationToken);

        context.AddRange(content.Nodes);
        context.AddRange(content.Preloads);
        context.AddRange(content.Resources);
        await context.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Imported {NodeCount} newbie nodes, {PreloadCount} preloads and {ResourceCount} preload resources from {Path}",
            content.Nodes.Count,
            content.Preloads.Count,
            content.Resources.Count,
            path);

        return content;
    }
}
