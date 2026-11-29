using UnityEngine;

namespace GridSystem
{

    public class Grid
    {
        public const float WaterLevel = 0f;

        // Size of the Cell, Half of this number is Cells center.
        public float CellSize = 1;
        // Size of the Grid.
        public Vector2Int Size { get; private set; }
        public GridCell[,] Cells { get; private set; }

        public float[,] CornerHeights { get; private set; }

        public string Seed { get; private set; }

        public Grid(int x, int y, float cellSize, string seed)
        {
            Size = new Vector2Int(x, y);
            CellSize = cellSize;
            Seed = seed;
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

            float offsetX = seededRandom.Next(-10000, 10000);
            float offsetZ = seededRandom.Next(-10000, 10000);

            CornerHeights = new float[Size.x + 1, Size.y + 1];
            AnimationCurve heightCurve = terrainGenerationSettings.HeightCurve;
            float minTerrainHeight = terrainGenerationSettings.MinTerrainHeight;
            float maxTerrainHeight = terrainGenerationSettings.MaxTerrainHeight;
            float noiseScale = terrainGenerationSettings.NoiseScale;

            for (int z = 0; z <= Size.y; z++)
            {
                for (int x = 0; x <= Size.x; x++)
                {
                    float noiseValue = Mathf.PerlinNoise((x * noiseScale) + offsetX, (z * noiseScale) + offsetZ);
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
        // Find heighestCorner and the lowest corner for grid.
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
        public Vector3 CellToWorldPosition(int x, int z)
        {
            return new Vector3(
                x * CellSize + CellSize / 2f,
                GetCellAverageCornerHeight(x,z),
                z * CellSize + CellSize / 2f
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

            return CellType.GRASS;
        }



    }
}
