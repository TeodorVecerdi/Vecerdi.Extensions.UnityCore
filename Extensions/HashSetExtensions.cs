namespace Vecerdi.Extensions.UnityCore.Extensions;

public static class HashSetExtensions {
    extension<T>(HashSet<T> set) {
        public void AddRange(IEnumerable<T> items) {
            foreach (var item in items) {
                set.Add(item);
            }
        }
    }
}
