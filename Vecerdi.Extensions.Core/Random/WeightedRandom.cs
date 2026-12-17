namespace Vecerdi.Extensions.UnityCore.Random;

public sealed class WeightedRandom<T> {
    private readonly List<T> m_Elements = [];
    private readonly List<float> m_Weights = [];

    public WeightedRandom(IEnumerable<T> elements, IEnumerable<float> weights) {
        m_Elements.AddRange(elements);
        m_Weights.AddRange(weights);
        if (m_Weights.Count is 0) {
            throw new ArgumentException("At least one weight must be provided.");
        }

        if (m_Elements.Count != m_Weights.Count) {
            throw new ArgumentException("The number of elements must match the number of weights provided.");
        }

        foreach (var weight in m_Weights) {
            if (float.IsNaN(weight) || float.IsInfinity(weight) || weight < 0.0f) {
                throw new ArgumentException($"A weight must be a finite number that is not negative, and {weight} is not.", nameof(weights));
            }
        }

        var totalWeight = m_Weights.Sum();
        var cumulativeWeight = 0.0f;
        if (totalWeight <= 0.0f) {
            var uniformWeight = 1.0f / m_Weights.Count;
            for (var i = 0; i < m_Weights.Count; i++) {
                cumulativeWeight += uniformWeight;
                m_Weights[i] = cumulativeWeight;
            }

            return;
        }

        for (var i = 0; i < m_Weights.Count; i++) {
            cumulativeWeight += m_Weights[i];
            m_Weights[i] = cumulativeWeight / totalWeight;
        }
    }

    public T Next() {
        var randomValue = Rand.Float;
        for (var i = 0; i < m_Weights.Count; i++) {
            // Strictly less: a draw of exactly 0 must not pick a leading element whose weight is 0.
            if (randomValue < m_Weights[i]) {
                return m_Elements[i];
            }
        }

        return m_Elements[^1];
    }
}
