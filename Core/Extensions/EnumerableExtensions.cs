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

    // The BCL has this since .NET 9, and the two are ambiguous where both are visible.
#if !NET9_0_OR_GREATER
    public static IEnumerable<(int Index, TSource Item)> Index<TSource>(this IEnumerable<TSource> source) {
        // ReSharper disable PossibleMultipleEnumeration
        return IsEmptyArray(source) ? (IEnumerable<(int, TSource)>)[] : IndexIterator(source);
        // ReSharper restore PossibleMultipleEnumeration
    }
#endif

    public static IEnumerable<T> AppendIfNotNull<T>(this IEnumerable<T> source, T? item) {
        return item is not null ? source.Append(item) : source;
    }

    public static void ForEach<T>(this IEnumerable<T> source, Action<T> action) {
        foreach (var item in source) {
            action(item);
        }
    }

    // The BCL has this since .NET 6, and the two are ambiguous where both are visible.
#if !NET6_0_OR_GREATER
    public static IEnumerable<TSource> DistinctBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer = null) {
        if (source == null) throw new ArgumentNullException(nameof(source));
        if (keySelector == null) throw new ArgumentNullException(nameof(keySelector));
        return DistinctByIterator(source, keySelector, comparer);
    }

    /// <summary>Returns the maximum value in a generic sequence according to a specified key selector function.</summary>
    /// <typeparam name="TSource">The type of the elements of <paramref name="source" />.</typeparam>
    /// <typeparam name="TKey">The type of key to compare elements by.</typeparam>
    /// <param name="source">A sequence of values to determine the maximum value of.</param>
    /// <param name="keySelector">A function to extract the key for each element.</param>
    /// <returns>The value with the maximum key in the sequence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">No key extracted from <paramref name="source" /> implements the <see cref="IComparable" /> or <see cref="System.IComparable{TKey}" /> interface.</exception>
    /// <remarks>
    /// <para>If <typeparamref name="TKey" /> is a reference type and the source sequence is empty or contains only values that are <see langword="null" />, this method returns <see langword="null" />.</para>
    /// </remarks>
    public static TSource? MaxBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector) => source.MaxBy(keySelector, null);

    /// <summary>Returns the maximum value in a generic sequence according to a specified key selector function.</summary>
    /// <typeparam name="TSource">The type of the elements of <paramref name="source" />.</typeparam>
    /// <typeparam name="TKey">The type of key to compare elements by.</typeparam>
    /// <param name="source">A sequence of values to determine the maximum value of.</param>
    /// <param name="keySelector">A function to extract the key for each element.</param>
    /// <param name="comparer">The <see cref="IComparer{TKey}" /> to compare keys.</param>
    /// <returns>The value with the maximum key in the sequence.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">No key extracted from <paramref name="source" /> implements the <see cref="IComparable" /> or <see cref="IComparable{TKey}" /> interface.</exception>
    /// <remarks>
    /// <para>If <typeparamref name="TKey" /> is a reference type and the source sequence is empty or contains only values that are <see langword="null" />, this method returns <see langword="null" />.</para>
    /// </remarks>
    public static TSource? MaxBy<TSource, TKey>(this IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IComparer<TKey>? comparer) {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(keySelector);

        comparer ??= Comparer<TKey>.Default;

        using var e = source.GetEnumerator();

        if (!e.MoveNext()) {
            if (default(TSource) is null) {
                return default;
            }

            throw new InvalidOperationException("Sequence contains no elements.");
        }

        var value = e.Current;
        var key = keySelector(value);

        if (default(TKey) is null) {
            if (key is null) {
                var firstValue = value;

                do {
                    if (!e.MoveNext()) {
                        // All keys are null, surface the first element.
                        return firstValue;
                    }

                    value = e.Current;
                    key = keySelector(value);
                } while (key is null);
            }

            while (e.MoveNext()) {
                var nextValue = e.Current;
                var nextKey = keySelector(nextValue);
                if (nextKey is not null && comparer.Compare(nextKey, key) > 0) {
                    key = nextKey;
                    value = nextValue;
                }
            }
        } else {
            if (comparer == Comparer<TKey>.Default) {
                while (e.MoveNext()) {
                    var nextValue = e.Current;
                    var nextKey = keySelector(nextValue);
                    if (Comparer<TKey>.Default.Compare(nextKey, key) > 0) {
                        key = nextKey;
                        value = nextValue;
                    }
                }
            } else {
                while (e.MoveNext()) {
                    var nextValue = e.Current;
                    var nextKey = keySelector(nextValue);
                    if (comparer.Compare(nextKey, key) > 0) {
                        key = nextKey;
                        value = nextValue;
                    }
                }
            }
        }

        return value;
    }
#endif

    // Helper for DistinctBy, which the BCL has since .NET 6.
#if !NET6_0_OR_GREATER
    private static IEnumerable<TSource> DistinctByIterator<TSource, TKey>(IEnumerable<TSource> source, Func<TSource, TKey> keySelector, IEqualityComparer<TKey>? comparer) {
        var set = new HashSet<TKey>(comparer);
        foreach (var element in source) {
            if (set.Add(keySelector(element))) {
                yield return element;
            }
        }
    }
#endif

    // Helpers for Index, which the BCL has since .NET 9.
#if !NET9_0_OR_GREATER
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
#endif
}
