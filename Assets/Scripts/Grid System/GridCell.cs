using UnityEngine;

namespace GridSystem
{
    public struct GridCell
    {
        public int IndexX;
        public int IndexY;
        public Vector3 Position;
        public bool IsOccupied;
        public CellType Type;

        public override string ToString()
        {
            return $"Cell [{IndexX}, {IndexY}]\nPos: {Position}\nType:{Type}";
        }
        public Vector2Int ToCellPos() => new Vector2Int(IndexX, IndexY);
    }
}
