namespace Vecerdi.Extensions.UnityCore.Random {
    /// <summary>
    /// Supplies the raw random values that <see cref="Rand"/> draws from. Implementations must be pure,
    /// deterministic functions of <see cref="Seed"/> and the iteration index — the same
    /// <c>(Seed, iterations)</c> pair must always yield the same value. This purity is what lets
    /// <see cref="Rand"/> snapshot, restore, and reseed its state without replaying prior draws.
    /// </summary>
    public interface IRandomProvider {
        /// <summary>
        /// Seed used to generate values
        /// </summary>
        ulong Seed { get; set; }

        /// <summary>
        /// Returns a random 64-bit word, across its full range, derived purely from <see cref="Seed"/> and
        /// <paramref name="index"/>.
        /// </summary>
        ulong GetUInt64(ulong index);
    }
}
