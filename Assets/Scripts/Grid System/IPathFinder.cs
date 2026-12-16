using System.Collections.Generic;
using UnityEngine;

namespace GridSystem.Pathfinding
{
    public interface IPathFinder
    {
        List<Vector2Int> GetPath(Vector2Int start, Vector2Int goal);
    }
}