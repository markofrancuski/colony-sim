using UnityEngine;

namespace GridSystem
{
    [System.Serializable]
    public class TerrainRulesSettings
    {
        /// <summary>
        /// Must be less than cliff slope.
        /// </summary>
        [Range(0, 1f)]
        public float MaxBuildSlope = 0.4f;

        public float SlopeCostMultiplier = 1f;

    }
}
