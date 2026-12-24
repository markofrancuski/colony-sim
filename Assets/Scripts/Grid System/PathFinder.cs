using System.Collections.Generic;
using UnityEngine;

namespace GridSystem.Pathfinding
{
    public class PathFinder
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

        // A* alogrithmn
        public List<Vector2Int> GetPath(Vector2Int start, Vector2Int goal, TerrainRulesSettings terrainRules)
        {
            List<Vector2Int> path = new List<Vector2Int>();

            Dictionary<Vector2Int, float> costSoFar = new Dictionary<Vector2Int, float>();
            CameFrom.Clear();

            List<Vector2Int> frontier = new List<Vector2Int>();

            if (start == goal)
            {
                return path;
            }

            if (!_grid.IsWalkable(start.x, start.y) || !_grid.IsWalkable(goal.x, goal.y))
            {
                return path;
            }

            costSoFar.Add(start, 0);
            frontier.Add(start);
            CameFrom[start] = start;


            while (frontier.Count > 0)
            {
                int cheapestCellIndex = 0;
                Vector2Int cheapestCellPos = FindCheapest(frontier, costSoFar, goal, out cheapestCellIndex);
                frontier.RemoveAt(cheapestCellIndex);
                if (cheapestCellPos == goal)
                {
                    break;
                }

                foreach (var neighbourCell in GetNeighbours(_grid.Cells[cheapestCellPos.x, cheapestCellPos.y]))
                {
                    float newCost = _grid.GetMovementCost(neighbourCell.x, neighbourCell.y, terrainRules) + costSoFar[cheapestCellPos];
     
                    if (!costSoFar.ContainsKey(neighbourCell) || newCost < costSoFar[neighbourCell])
                    {
                        costSoFar[neighbourCell] = newCost;
                        CameFrom[neighbourCell] = cheapestCellPos;
                        frontier.Add(neighbourCell);
                    }

                }
            }

            if (!CameFrom.ContainsKey(goal))
            {
                return path;
            }

            TraversePath(start, goal, out path);

            return path;
        }


        private float GetManhattanDistance(Vector2Int from, Vector2Int goal)
        {
            int deltaX = Mathf.Abs(goal.x - from.x);
            int deltaZ = Mathf.Abs(goal.y - from.y);
            return deltaX + deltaZ;
        }
        private Vector2Int FindCheapest(List<Vector2Int> list, Dictionary<Vector2Int, float> costSoFar, Vector2Int goal, out int cheapestIndex)
        {
            cheapestIndex = 0;
            float cheapsetCost = costSoFar[list[0]] + GetManhattanDistance(list[0], goal);
            float fCost = cheapsetCost;

            for (int i = 0; i < list.Count; i++) 
            {
                fCost = costSoFar[list[i]] + GetManhattanDistance(list[i], goal);
                if (fCost < cheapsetCost)
                {
                    cheapsetCost = fCost;
                    cheapestIndex = i;
                }
            }

            return list[cheapestIndex];
        }
        private void TraversePath(Vector2Int start, Vector2Int goal, out List<Vector2Int> path)
        {
            path = new List<Vector2Int>();
            Vector2Int current = goal;
            while (current != start)
            {
                path.Add(current);
                current = CameFrom[current];
            }
            path.Add(start);
            path.Reverse();
        }
        private List<Vector2Int> GetNeighbours(GridCell cell)
        {
            List<Vector2Int> neighbours = new List<Vector2Int>();

            for (int i = 0; i < NeighbourOffsets.Length; i++)
            {
                Vector2Int currentPosition = new Vector2Int(cell.IndexX, cell.IndexY) + NeighbourOffsets[i];
                if (_grid.IsWalkable(currentPosition.x, currentPosition.y))
                {
                    neighbours.Add(currentPosition);
                }
            }

            return neighbours;
        }
    }
}