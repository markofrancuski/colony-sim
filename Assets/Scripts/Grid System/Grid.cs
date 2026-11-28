using UnityEngine;

namespace GridSystem
{
    public class Grid
    {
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

        public void GenerateHeights(float noiseScale, float maxTerrainHeight)
        {
            int seedHash = Seed.GetHashCode();
            System.Random seededRandom = new System.Random(seedHash);

            float offsetX = seededRandom.Next(-10000, 10000);
            float offsetZ = seededRandom.Next(-10000, 10000);

            CornerHeights = new float[Size.x + 1, Size.y + 1];
            for (int z = 0; z <= Size.y; z++)
            {
                for (int x = 0; x <= Size.x; x++)
                {
                    float noiseValue = Mathf.PerlinNoise((x *  noiseScale) + offsetX, (z * noiseScale) + offsetZ);
                    CornerHeights[x, z] = noiseValue * maxTerrainHeight;
                }
            }
        }
        public void Initialize()
        {
            Cells = new GridCell[Size.x, Size.y];

            for (int i = 0; i < Size.x; i++)
            {
                for(int j = 0; j < Size.y; j++)
                {
                    Vector3 position = CellToWorldPosition( i, j);
          
                    Cells[i, j] = new GridCell()
                    {
                        Position = position,
                        IsOccupied = false,
                        IndexX = i,
                        IndexY = j,
                    };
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

            return cell.x >= 0 && cell.y >= 0 && cell.x < Size.x && cell.y < Size.y;
        }
    }
}