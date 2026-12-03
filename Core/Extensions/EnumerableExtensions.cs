using System.Collections;

namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class EnumerableExtensions {
    public static T? FirstOfTypeOrDefault<T>(this IEnumerable source) {
        ArgumentNullException.ThrowIfNull(source);
        foreach (var item in source) {
            if (item is T typedItem) {
                return typedItem;
            }
        }

        return default;
    }

    public static T FirstOfType<T>(this IEnumerable source) {
        ArgumentNullException.ThrowIfNull(source);
        foreach (var item in source) {
            if (item is T typedItem) {
                return typedItem;
            }
        }

        throw new InvalidOperationException($"No element of type {typeof(T)} found in the source collection.");
    }

    public static IEnumerable<T> AppendIfNotNull<T>(this IEnumerable<T> source, T? item) {
        return item is not null ? source.Append(item) : source;
    }

    public static void ForEach<T>(this IEnumerable<T> source, Action<T> action) {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(action);
        foreach (var item in source) {
            action(item);
        }
    }
}
