using Game.Database.Templates;
using Microsoft.EntityFrameworkCore;

namespace Game.Database.Tests;

internal static class TemplateModel
{
    internal static TemplateDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<TemplateDbContext>()
            .UseSqlServer("Server=model-only;Database=model-only;")
            .Options);

    internal static List<KeyValuePair<string, string>> AllColumnsOf<TEntity>(params (string Column, string Value)[] overrides)
    {
        using var context = CreateContext();

        var values = context.Model.FindEntityType(typeof(TEntity))!.GetProperties()
            .Where(property => property.Name != "RowNumber")
            .ToDictionary(property => property.GetColumnName(), property => DefaultText(property.ClrType));

        foreach (var (column, value) in overrides)
        {
            values[column] = value;
        }

        return values.Select(pair => new KeyValuePair<string, string>(pair.Key, pair.Value)).ToList();
    }

    private static string DefaultText(Type type) =>
        type == typeof(bool) ? "false"
        : type == typeof(DateTime) ? "2000-01-01 00:00:00"
        : type == typeof(string) ? ""
        : "0";
}
