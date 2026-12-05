using System;
using UnityEngine;

namespace GridSystem
{
    [CreateAssetMenu(fileName = "WorldGenerationPreset", menuName = "Colony Sim/WorldGenerationPreset")]
    public class WorldGenerationPreset : ScriptableObject
    {
        public TerrainGenerationSettings Terrain = new();   
        public TerrainClassificationSettings TerrainClassification = new();

        public event Action Changed;

        private void OnValidate()
        {
            TerrainClassification.CliffSlope = Mathf.Max(0f, TerrainClassification.CliffSlope);
            TerrainClassification.BeachHeight = Mathf.Max(0f, TerrainClassification.BeachHeight);

            Terrain.NoiseScale = Mathf.Max(0f, Terrain.NoiseScale);
            Terrain.OctaveCount = Mathf.Max(1, Terrain.OctaveCount);
            Terrain.Lacunarity = Mathf.Max(1, Terrain.Lacunarity);

            TerrainClassification.GravelPatch.NoiseScale = Mathf.Max(0f, TerrainClassification.GravelPatch.NoiseScale);
            TerrainClassification.ClayPatch.NoiseScale = Mathf.Max(0f, TerrainClassification.ClayPatch.NoiseScale);
            TerrainClassification.DirtPatch.NoiseScale = Mathf.Max(0f, TerrainClassification.DirtPatch.NoiseScale);

            Changed?.Invoke();
        }
    }
}
