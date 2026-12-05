using UnityEngine;

namespace GridSystem
{
    [System.Serializable]
    public class TerrainGenerationSettings
    {
        /// <summary>
        /// How much generated map is zoomed.
        /// </summary>
        public float NoiseScale = 0.084f;
        public float MinTerrainHeight = -2f;
        public float MaxTerrainHeight = 5f;
        public AnimationCurve HeightCurve = new AnimationCurve(
            new Keyframe[]
            {
                new Keyframe(0, 0),
                new Keyframe(0.3f, 0.4f),
                new Keyframe(0.7f, 0.4f),
                new Keyframe(1, 1)
            });

        [Min(1)]
        public int OctaveCount = 1;
        [Min(1)]
        public float Lacunarity = 2f;
        [Range(0,1)]
        public float Persistence = 0.5f;

    }
}
