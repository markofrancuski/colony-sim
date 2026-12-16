using System.Collections.Generic;
using UnityEngine;

namespace GridSystem.Pathfinding
{
    public class PathFinder : IPathFinder
    {
        private Grid _grid;

        public HashSet<GridCell> VisitedCells = new HashSet<GridCell>();

        public PathFinder(Grid grid)
        {
            this._grid = grid;   
        }

        public List<Vector2Int> GetPath(Vector2Int start, Vector2Int goal)
        {
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            List<Vector2Int> path = new List<Vector2Int>();
            VisitedCells.Clear();

            if (!_grid.IsWalkable(start.x, start.y))
            {
                return path;
            }

            queue.Enqueue(start);
            VisitedCells.Add(_grid.Cells[start.x, start.y]);

            while (queue.Count > 0) 
            { 
                Vector2Int currentPosition = queue.Dequeue();
                if (_grid.IsCellInside(currentPosition.x, currentPosition.y))
                {
                    GridCell currentCell = _grid.Cells[currentPosition.x, currentPosition.y];

                    foreach (var neighbouringCell in GetNeighbours(currentCell, VisitedCells))
                    {
                        VisitedCells.Add(_grid.Cells[neighbouringCell.x, neighbouringCell.y]);
                        queue.Enqueue(neighbouringCell);
                    }
                }
            }

            return path;
        }

        private List<Vector2Int> GetNeighbours(GridCell cell, HashSet<GridCell> visited)
        {
            List<Vector2Int> neighbours = new List<Vector2Int>();

            int x = cell.IndexX - 1;
            int z = cell.IndexY;
            if (_grid.IsWalkable(x, z) && !visited.Contains(_grid.Cells[x, z]))
            {
                neighbours.Add(new Vector2Int(x, z));
            }

            x = cell.IndexX + 1;
            z = cell.IndexY;
            if (_grid.IsWalkable(x, z) && !visited.Contains(_grid.Cells[x, z]))
            {
                neighbours.Add(new Vector2Int(x, z));
            }

            x = cell.IndexX;
            z = cell.IndexY - 1;
            if (_grid.IsWalkable(x, z) && !visited.Contains(_grid.Cells[x, z]))
            {
                neighbours.Add(new Vector2Int(x, z));
            }

            x = cell.IndexX;
            z = cell.IndexY + 1;
            if (_grid.IsWalkable(x, z) && !visited.Contains(_grid.Cells[x, z]))
            {
                neighbours.Add(new Vector2Int(x, z));
            }

            return neighbours;
        }
    }
}