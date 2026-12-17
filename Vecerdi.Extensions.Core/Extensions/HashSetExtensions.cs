namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class HashSetExtensions {
    public static void AddRange<T>(this HashSet<T> set, IEnumerable<T> items) {
        ArgumentNullException.ThrowIfNull(set);
        ArgumentNullException.ThrowIfNull(items);
        foreach (var item in items) {
            set.Add(item);
        }
    }
}
