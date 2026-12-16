using System.Collections.Generic;
using UnityEngine;

namespace GridSystem.Pathfinding
{
    public class PathFinder : IPathFinder
    {

        private static readonly Vector2Int[] NeighbourOffsets = new Vector2Int[]
        {
            Vector2Int.left,
            Vector2Int.right,
            Vector2Int.down,
            Vector2Int.up,
        };

        private Grid _grid;

        /// <summary>
        /// Key: Current/Visited Cell <br/>
        /// Value: From Which cell we came from
        /// </summary>
        public Dictionary<Vector2Int, Vector2Int> CameFrom = new();

        public PathFinder(Grid grid)
        {
            this._grid = grid;   
        }

        public List<Vector2Int> GetPath(Vector2Int start, Vector2Int goal)
        {
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            List<Vector2Int> path = new List<Vector2Int>();

            CameFrom.Clear();

            if (!_grid.IsWalkable(start.x, start.y) || !_grid.IsWalkable(goal.x, goal.y))
            {
                return path;
            }

            queue.Enqueue(start);
            CameFrom[start] = start;

            while (queue.Count > 0) 
            { 
                Vector2Int currentPosition = queue.Dequeue();

                if (currentPosition == goal)
                {
                    break;
                }

                if (_grid.IsCellInside(currentPosition.x, currentPosition.y))
                {
                    GridCell currentCell = _grid.Cells[currentPosition.x, currentPosition.y];

                    foreach (var neighbouringCell in GetNeighbours(currentCell))
                    {
                        CameFrom[neighbouringCell] = currentPosition;
                        queue.Enqueue(neighbouringCell);
                    }
                }
            }

            if (!CameFrom.ContainsKey(goal))
            {
                return path;
            }

            Vector2Int current = goal;
            while (current != start)
            {
                path.Add(current);
                current = CameFrom[current];
            }
            path.Add(start);

            path.Reverse();

            return path;
        }


        private List<Vector2Int> GetNeighbours(GridCell cell)
        {
            List<Vector2Int> neighbours = new List<Vector2Int>();

            for (int i = 0; i < NeighbourOffsets.Length; i++)
            {
                Vector2Int currentPosition = new Vector2Int(cell.IndexX, cell.IndexY) + NeighbourOffsets[i];
                if (_grid.IsWalkable(currentPosition.x, currentPosition.y) && !CameFrom.ContainsKey(currentPosition))
                {
                    neighbours.Add(currentPosition);
                }
            }

            return neighbours;
        }
    }
}