using System.Globalization;
using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace Game.Database.Templates.Import;

public sealed class TemplateRowFactory
{
    private const string DateFormat = "yyyy-MM-dd HH:mm:ss";

    private readonly Dictionary<(string Section, string Element), TableBinding> _bindings;

    public TemplateRowFactory(IModel model)
    {
        _bindings = TemplateTables.All.ToDictionary(
            table => (table.Section, table.Element),
            table => TableBinding.Create(table, model.FindEntityType(table.EntityType)
                ?? throw new InvalidOperationException($"{table.EntityType.Name} is not part of the template model")));
    }

    public TemplateTable Table(TempInfoRecord record) => Binding(record).Table;

    public object Create(TempInfoRecord record, int rowNumber)
    {
        var binding = Binding(record);
        var row = Activator.CreateInstance(binding.Table.EntityType)!;
        var assigned = new HashSet<string>(StringComparer.Ordinal);

        binding.RowNumber.SetValue(row, rowNumber);

        foreach (var (column, value) in record.Attributes)
        {
            if (!binding.Columns.TryGetValue(column, out var property))
            {
                throw new InvalidOperationException($"{record.Section}/{record.Element} row {rowNumber} has unknown attribute '{column}'");
            }

            property.SetValue(row, Convert(value, property.PropertyType, record, column, rowNumber));
            assigned.Add(column);
        }

        foreach (var (column, property) in binding.Columns)
        {
            if (!assigned.Contains(column) && Nullable.GetUnderlyingType(property.PropertyType) is null && property.PropertyType.IsValueType)
            {
                throw new InvalidOperationException($"{record.Section}/{record.Element} row {rowNumber} is missing attribute '{column}'");
            }
        }

        return row;
    }

    private TableBinding Binding(TempInfoRecord record) =>
        _bindings.TryGetValue((record.Section, record.Element), out var binding)
            ? binding
            : throw new InvalidOperationException($"No template table for {record.Section}/{record.Element}");

    private static object Convert(string value, Type type, TempInfoRecord record, string column, int rowNumber)
    {
        try
        {
            return type switch
            {
                _ when type == typeof(string) => value,
                _ when type == typeof(int) => int.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture),
                _ when type == typeof(long) => long.Parse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture),
                _ when type == typeof(bool) => value switch
                {
                    "true" => true,
                    "false" => false,
                    _ => throw new FormatException($"'{value}' is not 'true' or 'false'"),
                },
                _ when type == typeof(DateTime) => DateTime.ParseExact(value, DateFormat, CultureInfo.InvariantCulture),
                _ => throw new NotSupportedException($"Unsupported column type {type.Name}"),
            };
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException($"{record.Section}/{record.Element} row {rowNumber}, attribute '{column}': {exception.Message}", exception);
        }
    }

    private sealed record TableBinding(TemplateTable Table, PropertyInfo RowNumber, Dictionary<string, PropertyInfo> Columns)
    {
        public static TableBinding Create(TemplateTable table, IEntityType entityType)
        {
            var storeObject = StoreObjectIdentifier.Table(entityType.GetTableName()!, entityType.GetSchema());
            var key = entityType.FindPrimaryKey()!.Properties.Single();
            var columns = entityType.GetProperties()
                .Where(property => property != key)
                .ToDictionary(property => property.GetColumnName(storeObject)!, property => property.PropertyInfo!, StringComparer.Ordinal);

            return new TableBinding(table, key.PropertyInfo!, columns);
        }
    }
}
