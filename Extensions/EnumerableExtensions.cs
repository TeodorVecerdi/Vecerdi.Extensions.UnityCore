using System.Collections;
using System.Runtime.CompilerServices;

namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class EnumerableExtensions {
    public static T? FirstOfTypeOrDefault<T>(this IEnumerable source) {
        foreach (var item in source) {
            if (item is T typedItem) {
                return typedItem;
            }
        }

        return default;
    }

    public static T FirstOfType<T>(this IEnumerable source) {
        foreach (var item in source) {
            if (item is T typedItem) {
                return typedItem;
            }
        }

        throw new InvalidOperationException($"No element of type {typeof(T)} found in the source collection.");
    }

    public static IEnumerable<(int Index, TSource Item)> Index<TSource>(this IEnumerable<TSource> source) {
        // ReSharper disable PossibleMultipleEnumeration
        return IsEmptyArray(source) ? (IEnumerable<(int, TSource)>)[] : IndexIterator(source);
        // ReSharper restore PossibleMultipleEnumeration
    }

    public static IEnumerable<T> AppendIfNotNull<T>(this IEnumerable<T> source, T? item) {
        return item is not null ? source.Append(item) : source;
    }

    public static void ForEach<T>(this IEnumerable<T> source, Action<T> action) {
        foreach (var item in source) {
            action(item);
        }
    }

    public static IEnumerable<TSource> DistinctBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer = null) {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (keySelector == null) throw new ArgumentNullException(nameof(keySelector));
        return DistinctByIterator(source, keySelector, comparer);
    }

    private static IEnumerable<TSource> DistinctByIterator<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer) {
        var set = new HashSet<TKey>(comparer);
        foreach (var element in source) {
            if (set.Add(keySelector(element))) {
                yield return element;
            }
        }
    }

#nullable disable
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsEmptyArray<TSource>(IEnumerable<TSource> source) {
        return source is TSource[] { Length: 0 };
    }

    private static IEnumerable<(int Index, TSource Item)> IndexIterator<TSource>(IEnumerable<TSource> source) {
        var index = -1;
        foreach (var item in source) {
            checked { ++index; }

            yield return (index, item);
        }
    }
    // ReSharper disable once UnusedNullableDirective
#nullable enable
}
