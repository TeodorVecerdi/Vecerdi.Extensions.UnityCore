using System.Threading.Tasks;

namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class EnumerableAsyncExtensions {
    public static async UniTask<List<T>> ToList<T>(this UniTask<IEnumerable<T>> source) {
        return (await source).ToList();
    }

    public static async UniTask<List<T>> ToList<T>(this Task<IEnumerable<T>> source) {
        return (await source).ToList();
    }

    public static async UniTask<List<T>> ToList<T>(this UniTask<IOrderedEnumerable<T>> source) {
        return (await source).ToList();
    }

    public static async UniTask<HashSet<T>> ToHashSet<T>(this UniTask<IEnumerable<T>> source) {
        return (await source).ToHashSet();
    }

    public static async UniTask<HashSet<T>> ToHashSet<T>(this UniTask<List<T>> source) {
        return (await source).ToHashSet();
    }

    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this UniTask<IEnumerable<TSource>> source, Func<TSource, UniTask<TResult>> selector) {
        return await (await source).Select(selector);
    }

    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this UniTask<IEnumerable<TSource>> source, Func<TSource, TResult> selector) {
        return (await source).Select(selector);
    }

    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this UniTask<List<TSource>> source, Func<TSource, UniTask<TResult>> selector) {
        return await (await source).Select(selector);
    }

    public static async UniTask<IEnumerable<TResult>> SelectAsync<TSource, TResult>(this UniTask<List<TSource>> source, Func<TSource, TResult> selector) {
        return (await source).Select(selector);
    }

    public static async UniTask<IEnumerable<T>> WhereAsync<T>(this UniTask<IEnumerable<T>> source, Func<T, bool> predicate) {
        return (await source).Where(predicate);
    }

    public static async UniTask<IEnumerable<T>> WhereAsync<T>(this UniTask<List<T>> source, Func<T, bool> predicate) {
        return (await source).Where(predicate);
    }

    public static async UniTask<IOrderedEnumerable<TSource>> OrderByAsync<TSource, TKey>(this UniTask<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderBy(keySelector);
    }

    public static async UniTask<IOrderedEnumerable<TSource>> OrderByAsync<TSource, TKey>(this UniTask<List<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderBy(keySelector);
    }

    public static async UniTask<IOrderedEnumerable<TSource>> OrderByDescendingAsync<TSource, TKey>(this UniTask<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderByDescending(keySelector);
    }

    public static async UniTask<IOrderedEnumerable<TSource>> OrderByDescendingAsync<TSource, TKey>(this UniTask<List<TSource>> source, Func<TSource, TKey> keySelector) {
        return (await source).OrderByDescending(keySelector);
    }

    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this UniTask<IEnumerable<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this UniTask<List<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this UniTask<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }

    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this UniTask<List<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }

    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this Task<IEnumerable<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TKey, TValue>(this Task<List<TValue>> source, Func<TValue, TKey> keySelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector);
    }

    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this Task<IEnumerable<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }

    public static async UniTask<Dictionary<TKey, TValue>> ToDictionaryAsync<TSource, TKey, TValue>(this Task<List<TSource>> source, Func<TSource, TKey> keySelector, Func<TSource, TValue> elementSelector) where TKey : notnull {
        return (await source).ToDictionary(keySelector, elementSelector);
    }
}
