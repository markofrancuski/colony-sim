using UnityEngine;

namespace GridSystem
{
    [System.Serializable]
    public class TerrainPatchSettings
    {
        [Min(0f)]
        public float NoiseScale = 0.1f;
        [Range(0,1)]
        public float Threshold = 0.7f;
    }
}
