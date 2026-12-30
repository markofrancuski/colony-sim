using System;
using UnityEngine;

namespace GridSystem
{

    public class Grid
    {
        public const float WaterLevel = 0f;

        /// <summary>
        /// Size of the Cell, Half of this number is Cells center.
        /// </summary>
        public float CellSize = 1;
        /// <summary>
        /// Size of the Grid.
        /// </summary>
        public Vector2Int Size { get; private set; }
        public GridCell[,] Cells { get; private set; }
        public float[,] CornerHeights { get; private set; }
        public string Seed { get; private set; }

        private readonly Vector2 _gravelPatchOffset;
        private readonly Vector2 _clayPatchOffset;
        private readonly Vector2 _dirtPatchOffset;
        private const int PatchSeedSalt = 73856093;

        public Grid(int x, int y, float cellSize, string seed)
        {
            Size = new Vector2Int(x, y);
            CellSize = cellSize;
            Seed = seed;

            System.Random patchRandom = new System.Random(seed.GetHashCode() ^ PatchSeedSalt);
            _gravelPatchOffset = new Vector2(patchRandom.Next(-10000, 10000), patchRandom.Next(-10000, 10000));
            _clayPatchOffset = new Vector2(patchRandom.Next(-10000, 10000), patchRandom.Next(-10000, 10000));
            _dirtPatchOffset = new Vector2(patchRandom.Next(-10000, 10000), patchRandom.Next(-10000, 10000));

        }

        public void Initialize(TerrainClassificationSettings settings)
        {
            Cells = new GridCell[Size.x, Size.y];

            for (int x = 0; x < Size.x; x++)
            {
                for(int z = 0; z < Size.y; z++)
                {
                    Vector3 position = CellToWorldPosition( x, z);

                    Cells[x, z] = new GridCell()
                    {
                        Position = position,
                        IsOccupied = false,
                        IndexX = x,
                        IndexY = z,
                        Type = ClassifyCell(x, z, settings)
                    };
                }

            }
        }
        public void GenerateHeights(TerrainGenerationSettings terrainGenerationSettings)
        {
            int seedHash = Seed.GetHashCode();
            System.Random seededRandom = new System.Random(seedHash);

            CornerHeights = new float[Size.x + 1, Size.y + 1];
            AnimationCurve heightCurve = terrainGenerationSettings.HeightCurve;
            float minTerrainHeight = terrainGenerationSettings.MinTerrainHeight;
            float maxTerrainHeight = terrainGenerationSettings.MaxTerrainHeight;
            float noiseScale = terrainGenerationSettings.NoiseScale;

            int octaveCount = terrainGenerationSettings.OctaveCount;
            float lacunarity = terrainGenerationSettings.Lacunarity;
            float persistence = terrainGenerationSettings.Persistence;

            Vector2[] octaveOffsets = new Vector2[octaveCount];

            float maxPossibleNoiseSum = 0f;
            float octaveAmplitude = 1f;

            for (int i = 0; i < octaveCount; i++)
            {
                octaveOffsets[i] = new Vector2(seededRandom.Next(-10000, 10000), seededRandom.Next(-10000, 10000));
                maxPossibleNoiseSum += octaveAmplitude;
                octaveAmplitude *= persistence;
            }

            for (int z = 0; z <= Size.y; z++)
            {
                for (int x = 0; x <= Size.x; x++)
                {
                    float frequency = 1f;
                    float amplitude = 1f;
                    float noiseSum = 0f;

                    for (int octaveIndex = 0; octaveIndex < octaveCount; octaveIndex++) 
                    {
                        noiseSum += Mathf.PerlinNoise(
                            (x * noiseScale * frequency) + octaveOffsets[octaveIndex].x, 
                            (z * noiseScale * frequency) + octaveOffsets[octaveIndex].y
                            ) * amplitude;
                        frequency *= lacunarity;
                        amplitude *= persistence;
                    }
                    float noiseValue = Mathf.Clamp01(noiseSum / maxPossibleNoiseSum);
                    CornerHeights[x, z] = Mathf.Lerp(minTerrainHeight, maxTerrainHeight, heightCurve.Evaluate(noiseValue));
                }
            }
        }

        public float GetCellAverageCornerHeight(int x, int z)
        {
            float average = (
                CornerHeights[x, z] + 
                CornerHeights[x + 1, z] +
                CornerHeights[x, z + 1] +
                CornerHeights[x + 1, z + 1]
                ) / 4;

            return average;

        }
        /// <summary>
        /// Find heighestCorner and the lowest corner for grid.
        /// </summary>
        public float GetCellSlope(int x, int z)
        {
            float min = Mathf.Min(Mathf.Min(CornerHeights[x, z], CornerHeights[x + 1, z]), Mathf.Min(CornerHeights[x, z + 1], CornerHeights[x + 1, z + 1]));
            float max = Mathf.Max(Mathf.Max(CornerHeights[x, z], CornerHeights[x + 1, z]), Mathf.Max(CornerHeights[x, z + 1], CornerHeights[x + 1, z + 1]));

            float slope = max - min;
            return slope;
        }

        /// <summary>
        /// Checks if Cell is inside the grid or not.
        /// </summary>
        public bool IsCellInside(int cellX, int cellZ)
        {
            return cellX >= 0 && cellX < Size.x && cellZ >= 0 && cellZ < Size.y;
        }


        public bool IsWalkable(Vector2Int pos)
        {
            return IsWalkable(pos.x, pos.y);
        }
        public bool IsWalkable(int x, int z)
        {
            if (!IsCellInside(x,z))
            {
                return false;
            }

            if (Cells[x,z].IsOccupied)
            {
                return false;
            }

            switch (Cells[x,z].Type)
            {
                case CellType.NONE:
                case CellType.CLIFF:
                case CellType.WATER:
                    return false;

                default:
                    return true;
            }
        }

        public float GetMovementCost(int x, int z, TerrainRulesSettings settings)
        {
            if (!IsWalkable(x,z))
            {
                return Mathf.Infinity;
            }

            GridCell cell = Cells[x, z];
            return GetBaseMovementCost(cell.Type) + GetCellSlope(x,z) * settings.SlopeCostMultiplier;
        }

        public bool CanBuild(int x, int z, TerrainRulesSettings terrainRules)
        {
            if (!IsWalkable(x,z))
            {
                return false;
            }

            float cellSlope = GetCellSlope(x, z);
            return cellSlope < terrainRules.MaxBuildSlope;
        }

        public Vector3 CellToWorldPosition(int x, int z)
        {
            return new Vector3(
                x * CellSize + CellSize / 2f,
                GetCellAverageCornerHeight(x, z),
                z * CellSize + CellSize / 2f
                );
        }
        public Vector3 CellToWorldPosition(Vector2Int position)
        {
            return new Vector3(
              position.x * CellSize + CellSize / 2f,
              GetCellAverageCornerHeight(position.x, position.y),
              position.y * CellSize + CellSize / 2f
            );
        }

        public bool TryWorldPositionToCell(Vector3 worldPosition, out Vector2Int cell)
        {
            cell = new Vector2Int(
                Mathf.FloorToInt(worldPosition.x / CellSize),
                Mathf.FloorToInt(worldPosition.z / CellSize)
                );

            return IsCellInside(cell.x, cell.y);
        }

        public bool TryOccupyCell(Vector2Int cell, TerrainRulesSettings terrainRules)
        {
            if (!CanBuild(cell.x, cell.y, terrainRules))
            {
                return false;
            }

            Cells[cell.x, cell.y].IsOccupied = true;
            return true;
        }

        private float GetBaseMovementCost(CellType type)
        {
            switch (type)
            {
                case CellType.NONE:
                    return 0f;

                case CellType.GRASS:
                case CellType.DIRT:
                    return 1f;

                case CellType.GRAVEL:
                case CellType.SAND:
                case CellType.CLAY:
                    return 2f;

                case CellType.WATER:
                    return 3f;

                case CellType.CLIFF:
                    return 4f;

                case CellType.MOUNTAIN:
                    return 5f;

                default:
                    return 0f;
            }
        }
        private bool IsInPatch(int x, int z, Vector2 offset, TerrainPatchSettings patchSettings)
        {
            float sampleX = (x + 0.5f) * patchSettings.NoiseScale + offset.x;
            float sampleZ = (z + 0.5f) * patchSettings.NoiseScale + offset.y;

            float noise = Mathf.PerlinNoise(sampleX, sampleZ);

            return noise > patchSettings.Threshold;
        }

        private CellType ClassifyCell(int x, int z, TerrainClassificationSettings settings)
        {
            float cellAverageHeight = GetCellAverageCornerHeight(x, z);
            if (cellAverageHeight < WaterLevel)
            {
                return CellType.WATER;
            }

            if (cellAverageHeight < WaterLevel + settings.BeachHeight)
            {
                return CellType.SAND;
            }

            bool isCliff = GetCellSlope(x,z) >= settings.CliffSlope;

            if (isCliff)
            {
                return CellType.CLIFF;
            }

            if (cellAverageHeight >= settings.MountainHeight)
            {
                return CellType.MOUNTAIN;
            }

            if (IsInPatch(x, z, _gravelPatchOffset, settings.GravelPatch))
            {
                return CellType.GRAVEL;
            }

            if (IsInPatch(x, z, _clayPatchOffset, settings.ClayPatch))
            {
                return CellType.CLAY;
            }

            if (IsInPatch(x, z, _dirtPatchOffset, settings.DirtPatch))
            {
                return CellType.DIRT;
            }

            return CellType.GRASS;
        }
    }
}
