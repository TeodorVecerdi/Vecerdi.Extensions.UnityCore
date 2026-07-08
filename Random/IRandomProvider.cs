namespace Vecerdi.Extensions.UnityCore.Random {
    public interface IRandomProvider {
        /// <summary>
        /// Seed used to generate values
        /// </summary>
        uint Seed { get; set; }

        /// <summary>
        /// Returns a random integer based on the seed and <paramref name="iterations"/>.
        /// </summary>
        uint GetUInt32(uint iterations);

        /// <summary>
        /// Returns a random float in [0, 1) based on the seed and <paramref name="iterations"/>.
        /// </summary>
        float GetFloat32(uint iterations);
    }
}
