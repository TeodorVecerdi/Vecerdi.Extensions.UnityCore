using System.Threading.Tasks;

namespace Vecerdi.Extensions.UnityCore.Extensions;

/// <summary>
/// LINQ operators on a task of a sequence, so that a chain does not have to be broken up to await its source. Every
/// operator accepts the same eight sources: a <see cref="UniTask{T}"/> or a <see cref="ValueTask{T}"/> of an
/// <see cref="IEnumerable{T}"/>, a <see cref="List{T}"/> or an <see cref="IOrderedEnumerable{T}"/>, and a
/// <see cref="Task{T}"/> of an <see cref="IEnumerable{T}"/> or a <see cref="List{T}"/>. Each returns a
/// <see cref="UniTask{T}"/>.
/// </summary>
public static class EnumerableAsyncExtensions {
    /// <summary>Awaits the sequence and copies it to a list.</summary>
    public static async UniTask<List<T>> ToListAsync<T>(this UniTask<IEnumerable<T>> source) {
        return (await source).ToList();
    }

    /// <summary>Awaits the sequence and copies it to a list.</summary>
    public static async UniTask<List<T>> ToListAsync<T>(this UniTask<List<T>> source) {
        return (await source).ToList();
    }

    /// <summary>Awaits the sequence and copies it to a list.</summary>
    public static async UniTask<List<T>> ToListAsync<T>(this UniTask<IOrderedEnumerable<T>> source) {
        return (await source).ToList();
    }

    /// <summary>Awaits the sequence and copies it to a list.</summary>
    public static async UniTask<List<T>> ToListAsync<T>(this ValueTask<IEnumerable<T>> source) {
        return (await source).ToList();
    }

    /// <summary>Awaits the sequence and copies it to a list.</summary>
    public static async UniTask<List<T>> ToListAsync<T>(this ValueTask<List<T>> source) {
        return (await source).ToList();
    }

    /// <summary>Awaits the sequence and copies it to a list.</summary>
    public static async UniTask<List<T>> ToListAsync<T>(this ValueTask<IOrderedEnumerable<T>> source) {
        return (await source).ToList();
    }

    /// <summary>Awaits the sequence and copies it to a list.</summary>
    public static async UniTask<List<T>> ToListAsync<T>(this Task<IEnumerable<T>> source) {
        return (await source).ToList();
    }

    /// <summary>Awaits the sequence and copies it to a list.</summary>
    public static async UniTask<List<T>> ToListAsync<T>(this Task<List<T>> source) {
        return (await source).ToList();
    }

    /// <summary>Awaits the sequence and copies it to a set.</summary>
    public static async UniTask<HashSet<T>> ToHashSetAsync<T>(this UniTask<IEnumerable<T>> source) {
        return (await source).ToHashSet();
    }

    /// <summary>Awaits the sequence and copies it to a set.</summary>
    public static async UniTask<HashSet<T>> ToHashSetAsync<T>(this UniTask<List<T>> source) {
        return (await source).ToHashSet();
    }

    /// <summary>Awaits the sequence and copies it to a set.</summary>
    public static async UniTask<HashSet<T>> ToHashSetAsync<T>(this UniTask<IOrderedEnumerable<T>> source) {
        return (await source).ToHashSet();
    }

    /// <summary>Awaits the sequence and copies it to a set.</summary>
    public static async UniTask<HashSet<T>> ToHashSetAsync<T>(this ValueTask<IEnumerable<T>> source) {
        return (await source).ToHashSet();
    }

    /// <summary>Awaits the sequence and copies it to a set.</summary>
    public static async UniTask<HashSet<T>> ToHashSetAsync<T>(this ValueTask<List<T>> source) {
        return (await source).ToHashSet();
    }

    /// <summary>Awaits the sequence and copies it to a set.</summary>
    public static async UniTask<HashSet<T>> ToHashSetAsync<T>(this ValueTask<IOrderedEnumerable<T>> source) {
        return (await source).ToHashSet();
    }

    /// <summary>Awaits the sequence and copies it to a set.</summary>
    public static async UniTask<HashSet<T>> ToHashSetAsync<T>(this Task<IEnumerable<T>> source) {
        return (await source).ToHashSet();
    }

    /// <summary>Awaits the sequence and copies it to a set.</summary>
    public static async UniTask<HashSet<T>> ToHashSetAsync<T>(this Task<List<T>> source) {
        return (await source).ToHashSet();
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this UniTask<IEnumerable<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this UniTask<List<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this UniTask<IOrderedEnumerable<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this ValueTask<IEnumerable<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this ValueTask<List<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this ValueTask<IOrderedEnumerable<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this Task<IEnumerable<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this Task<List<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this UniTask<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this UniTask<List<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this UniTask<IOrderedEnumerable<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this ValueTask<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this ValueTask<List<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this ValueTask<IOrderedEnumerable<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this Task<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }

    /// <summary>Awaits the sequence and builds a dictionary from it, as <c>ToDictionary</c> does.</summary>
    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this Task<List<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }

    /// <summary>Awaits the sequence and projects it. The selector runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this UniTask<IEnumerable<TSource>> source, Func<TSource, TResult> selector) {
        return (await source).Select(selector);
    }

    /// <summary>Awaits the sequence and projects it. The selector runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this UniTask<List<TSource>> source, Func<TSource, TResult> selector) {
        return (await source).Select(selector);
    }

    /// <summary>Awaits the sequence and projects it. The selector runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this UniTask<IOrderedEnumerable<TSource>> source, Func<TSource, TResult> selector) {
        return (await source).Select(selector);
    }

    /// <summary>Awaits the sequence and projects it. The selector runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this ValueTask<IEnumerable<TSource>> source, Func<TSource, TResult> selector) {
        return (await source).Select(selector);
    }

    /// <summary>Awaits the sequence and projects it. The selector runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this ValueTask<List<TSource>> source, Func<TSource, TResult> selector) {
        return (await source).Select(selector);
    }

    /// <summary>Awaits the sequence and projects it. The selector runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this ValueTask<IOrderedEnumerable<TSource>> source, Func<TSource, TResult> selector) {
        return (await source).Select(selector);
    }

    /// <summary>Awaits the sequence and projects it. The selector runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this Task<IEnumerable<TSource>> source, Func<TSource, TResult> selector) {
        return (await source).Select(selector);
    }

    /// <summary>Awaits the sequence and projects it. The selector runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this Task<List<TSource>> source, Func<TSource, TResult> selector) {
        return (await source).Select(selector);
    }

    /// <summary>Awaits the sequence, starts the selector for every element, and awaits all of them together. The results are in the order of the source.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this UniTask<IEnumerable<TSource>> source, Func<TSource, UniTask<TResult>> selector) {
        return await (await source).Select(selector);
    }

    /// <summary>Awaits the sequence, starts the selector for every element, and awaits all of them together. The results are in the order of the source.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this UniTask<List<TSource>> source, Func<TSource, UniTask<TResult>> selector) {
        return await (await source).Select(selector);
    }

    /// <summary>Awaits the sequence, starts the selector for every element, and awaits all of them together. The results are in the order of the source.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this UniTask<IOrderedEnumerable<TSource>> source, Func<TSource, UniTask<TResult>> selector) {
        return await (await source).Select(selector);
    }

    /// <summary>Awaits the sequence, starts the selector for every element, and awaits all of them together. The results are in the order of the source.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this ValueTask<IEnumerable<TSource>> source, Func<TSource, UniTask<TResult>> selector) {
        return await (await source).Select(selector);
    }

    /// <summary>Awaits the sequence, starts the selector for every element, and awaits all of them together. The results are in the order of the source.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this ValueTask<List<TSource>> source, Func<TSource, UniTask<TResult>> selector) {
        return await (await source).Select(selector);
    }

    /// <summary>Awaits the sequence, starts the selector for every element, and awaits all of them together. The results are in the order of the source.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this ValueTask<IOrderedEnumerable<TSource>> source, Func<TSource, UniTask<TResult>> selector) {
        return await (await source).Select(selector);
    }

    /// <summary>Awaits the sequence, starts the selector for every element, and awaits all of them together. The results are in the order of the source.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this Task<IEnumerable<TSource>> source, Func<TSource, UniTask<TResult>> selector) {
        return await (await source).Select(selector);
    }

    /// <summary>Awaits the sequence, starts the selector for every element, and awaits all of them together. The results are in the order of the source.</summary>
    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this Task<List<TSource>> source, Func<TSource, UniTask<TResult>> selector) {
        return await (await source).Select(selector);
    }

    /// <summary>Awaits the sequence and filters it. The predicate runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<T>> WhereAsync<T>(this UniTask<IEnumerable<T>> source, Func<T, bool> predicate) {
        return (await source).Where(predicate);
    }

    /// <summary>Awaits the sequence and filters it. The predicate runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<T>> WhereAsync<T>(this UniTask<List<T>> source, Func<T, bool> predicate) {
        return (await source).Where(predicate);
    }

    /// <summary>Awaits the sequence and filters it. The predicate runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<T>> WhereAsync<T>(this UniTask<IOrderedEnumerable<T>> source, Func<T, bool> predicate) {
        return (await source).Where(predicate);
    }

    /// <summary>Awaits the sequence and filters it. The predicate runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<T>> WhereAsync<T>(this ValueTask<IEnumerable<T>> source, Func<T, bool> predicate) {
        return (await source).Where(predicate);
    }

    /// <summary>Awaits the sequence and filters it. The predicate runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<T>> WhereAsync<T>(this ValueTask<List<T>> source, Func<T, bool> predicate) {
        return (await source).Where(predicate);
    }

    /// <summary>Awaits the sequence and filters it. The predicate runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<T>> WhereAsync<T>(this ValueTask<IOrderedEnumerable<T>> source, Func<T, bool> predicate) {
        return (await source).Where(predicate);
    }

    /// <summary>Awaits the sequence and filters it. The predicate runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<T>> WhereAsync<T>(this Task<IEnumerable<T>> source, Func<T, bool> predicate) {
        return (await source).Where(predicate);
    }

    /// <summary>Awaits the sequence and filters it. The predicate runs when the result is enumerated.</summary>
    public static async UniTask<IEnumerable<T>> WhereAsync<T>(this Task<List<T>> source, Func<T, bool> predicate) {
        return (await source).Where(predicate);
    }

    /// <summary>Awaits the sequence and orders it by a key, ascending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByAsync<TSource, TKey>(this UniTask<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderBy(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, ascending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByAsync<TSource, TKey>(this UniTask<List<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderBy(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, ascending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByAsync<TSource, TKey>(this UniTask<IOrderedEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderBy(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, ascending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByAsync<TSource, TKey>(this ValueTask<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderBy(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, ascending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByAsync<TSource, TKey>(this ValueTask<List<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderBy(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, ascending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByAsync<TSource, TKey>(this ValueTask<IOrderedEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderBy(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, ascending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByAsync<TSource, TKey>(this Task<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderBy(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, ascending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByAsync<TSource, TKey>(this Task<List<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderBy(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, descending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByDescendingAsync<TSource, TKey>(this UniTask<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderByDescending(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, descending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByDescendingAsync<TSource, TKey>(this UniTask<List<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderByDescending(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, descending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByDescendingAsync<TSource, TKey>(this UniTask<IOrderedEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderByDescending(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, descending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByDescendingAsync<TSource, TKey>(this ValueTask<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderByDescending(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, descending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByDescendingAsync<TSource, TKey>(this ValueTask<List<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderByDescending(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, descending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByDescendingAsync<TSource, TKey>(this ValueTask<IOrderedEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderByDescending(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, descending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByDescendingAsync<TSource, TKey>(this Task<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderByDescending(keySelector);
    }

    /// <summary>Awaits the sequence and orders it by a key, descending. The sorting happens when the result is enumerated.</summary>
    public static async UniTask<IOrderedEnumerable<TSource>> OrderByDescendingAsync<TSource, TKey>(this Task<List<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderByDescending(keySelector);
    }
}
