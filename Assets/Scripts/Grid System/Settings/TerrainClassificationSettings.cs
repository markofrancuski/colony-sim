using UnityEngine;

namespace GridSystem
{
    [System.Serializable]
    public class TerrainClassificationSettings
    {
        public float MountainHeight = 2f;
        [Min(0f)]
        public float CliffSlope = 1f;
        [Min(0f)]
        public float BeachHeight = 0.3f;

        public TerrainPatchSettings GravelPatch = new TerrainPatchSettings();
        public TerrainPatchSettings ClayPatch = new TerrainPatchSettings();
        public TerrainPatchSettings DirtPatch = new TerrainPatchSettings();

    }
}