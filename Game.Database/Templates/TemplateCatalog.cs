using System.Collections.Frozen;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Game.Database.Templates;

public sealed class TemplateCatalog
{
    private volatile FrozenDictionary<Type, ITemplateTableData>? _tables;

    public bool IsLoaded => _tables is not null;

    public int RowCount => Tables.Values.Sum(table => table.Count);

    private FrozenDictionary<Type, ITemplateTableData> Tables =>
        _tables ?? throw new InvalidOperationException("The template catalog has not been loaded");

    public async Task LoadAsync(TemplateDbContext context, CancellationToken cancellationToken)
    {
        var rows = new Dictionary<Type, IReadOnlyList<object>>();

        foreach (var entityType in context.Model.GetEntityTypes().Select(entityType => entityType.ClrType))
        {
            rows[entityType] = await (Task<IReadOnlyList<object>>)typeof(TemplateCatalog)
                .GetMethod(nameof(ReadTableAsync), BindingFlags.NonPublic | BindingFlags.Static)!
                .MakeGenericMethod(entityType)
                .Invoke(null, [context, cancellationToken])!;
        }

        Load(context.Model, rows);
    }

    public IReadOnlyList<TTemplate> All<TTemplate>()
        where TTemplate : class =>
        Table<TTemplate>().Rows;

    public TTemplate? Find<TTemplate>(int key)
        where TTemplate : class =>
        Table<TTemplate>().Find(key);

    public TTemplate Get<TTemplate>(int key)
        where TTemplate : class =>
        Find<TTemplate>(key) ?? throw new KeyNotFoundException($"{typeof(TTemplate).Name} {key} does not exist");

    internal void Load(IModel model, IReadOnlyDictionary<Type, IReadOnlyList<object>> rows)
    {
        var tables = new Dictionary<Type, ITemplateTableData>();

        foreach (var (type, tableRows) in rows)
        {
            var entityType = model.FindEntityType(type)
                ?? throw new InvalidOperationException($"{type.Name} is not part of the template model");

            var naturalKey = NaturalKey(entityType);

            if (naturalKey is not null
                && tableRows.GroupBy(row => Convert.ToInt32(naturalKey.GetValue(row))).FirstOrDefault(group => group.Count() > 1) is { } duplicate)
            {
                throw new InvalidOperationException($"{type.Name} has more than one row with {naturalKey.Name} {duplicate.Key}");
            }

            tables[type] = (ITemplateTableData)Activator.CreateInstance(
                typeof(TemplateTableData<>).MakeGenericType(type),
                tableRows,
                naturalKey)!;
        }

        _tables = tables.ToFrozenDictionary();
    }

    private TemplateTableData<TTemplate> Table<TTemplate>()
        where TTemplate : class =>
        Tables.TryGetValue(typeof(TTemplate), out var table)
            ? (TemplateTableData<TTemplate>)table
            : throw new InvalidOperationException($"{typeof(TTemplate).Name} is not a template table");

    private static PropertyInfo? NaturalKey(IEntityType entityType) =>
        entityType.GetIndexes()
            .Where(index => index.IsUnique && index.Properties.Count == 1)
            .Select(index => index.Properties[0].PropertyInfo)
            .FirstOrDefault();

    private static async Task<IReadOnlyList<object>> ReadTableAsync<TTemplate>(TemplateDbContext context, CancellationToken cancellationToken)
        where TTemplate : class =>
        await context.Set<TTemplate>()
            .AsNoTracking()
            .OrderBy(row => EF.Property<int>(row, "RowNumber"))
            .ToListAsync(cancellationToken);

    private interface ITemplateTableData
    {
        int Count { get; }
    }

    private sealed class TemplateTableData<TTemplate> : ITemplateTableData
        where TTemplate : class
    {
        private readonly FrozenDictionary<int, TTemplate>? _byKey;

        public TemplateTableData(IReadOnlyList<object> rows, PropertyInfo? naturalKey)
        {
            Rows = rows.Cast<TTemplate>().ToArray();

            if (naturalKey is not null)
            {
                _byKey = Rows.ToFrozenDictionary(row => Convert.ToInt32(naturalKey.GetValue(row)));
            }
        }

        public IReadOnlyList<TTemplate> Rows { get; }

        public int Count => Rows.Count;

        public TTemplate? Find(int key) =>
            _byKey is null
                ? throw new InvalidOperationException($"{typeof(TTemplate).Name} has no natural key to look up by")
                : _byKey.GetValueOrDefault(key);
    }
}
