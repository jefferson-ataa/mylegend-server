using System.Reflection;

namespace Game.Server.Players.Storage;

internal static class StorageDiscovery
{
    internal static IReadOnlyList<(Type Component, Type Implementation)> Discover<TAttribute>(
        IEnumerable<Type> candidateTypes,
        Type genericInterface,
        Func<TAttribute, int> order)
        where TAttribute : Attribute
    {
        var found = new List<(Type Component, Type Implementation, int Order)>();

        foreach (var type in candidateTypes)
        {
            if (type is not { IsAbstract: false, IsClass: true } || type.GetCustomAttribute<TAttribute>() is not { } attribute)
            {
                continue;
            }

            var interfaces = type.GetInterfaces()
                .Where(candidate => candidate.IsGenericType && candidate.GetGenericTypeDefinition() == genericInterface)
                .ToArray();

            if (interfaces.Length != 1)
            {
                throw new InvalidOperationException(
                    $"{type.Name} has [{typeof(TAttribute).Name}] but must implement exactly one {genericInterface.Name}, found {interfaces.Length}");
            }

            found.Add((interfaces[0].GetGenericArguments()[0], type, order(attribute)));
        }

        if (found.GroupBy(item => item.Component).FirstOrDefault(group => group.Count() > 1) is { } duplicate)
        {
            throw new InvalidOperationException(
                $"{duplicate.Key.Name} has more than one [{typeof(TAttribute).Name}]: {string.Join(", ", duplicate.Select(item => item.Implementation.Name))}");
        }

        return found.OrderBy(item => item.Order).ThenBy(item => item.Component.Name).Select(item => (item.Component, item.Implementation)).ToArray();
    }
}
