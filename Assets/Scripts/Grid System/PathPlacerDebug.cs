using System.Collections.Generic;
using UnityEngine;

namespace GridSystem.Pathfinding
{
    public class PathPlacerDebug : MonoBehaviour
    {

        public bool IsActive;

        public Vector2Int StartPos;
        public Vector2Int GoalPos;

        private List<Vector2Int> _path;

        [InspectorReadOnly] public GridGenerator GridSystem;

        void Start()
        {
            GridSystem = ServiceLocator.Get<GridGenerator>();
            if (GridSystem == null)
            {
                Debug.LogError($"Missing reference of {typeof(GridGenerator)}");
                return;
            }
        }

        private void Update()
        {
            if (Input.GetMouseButtonUp(0) && GridSystem.IsCellHit)
            {
                GoalPos = GridSystem.HitCellPosition;
                _path = GridSystem.PathFinding.GetPath(StartPos, GoalPos, GridSystem.TerrainRulesSettings);
            }
        }

        private void OnDrawGizmos()
        {
            if (!IsActive)
            {
                return;
            }

            if (!GridSystem)
            {
                return;
            }

            DrawMarkedPath();
        }

        private void DrawMarkedPath()
        {

            if (GridSystem.PathFinding == null)
            {
                return;
            }
            Gizmos.color = Color.black;

            foreach (Vector2Int cellPosition in GridSystem.PathFinding.CameFrom.Keys)
            {
                Gizmos.DrawSphere(GridSystem.Grid.Cells[cellPosition.x, cellPosition.y].Position, 0.15f);
            }

            if (_path != null)
            {
                Gizmos.color = Color.yellow;
                for (int i = 0; i < _path.Count; i++)
                {
                    Gizmos.DrawSphere(GridSystem.Grid.Cells[_path[i].x, _path[i].y].Position, 0.25f);
                    if (i < _path.Count - 1)
                    {
                        Gizmos.DrawLine(GridSystem.Grid.Cells[_path[i].x, _path[i].y].Position, GridSystem.Grid.Cells[_path[i + 1].x, _path[i + 1].y].Position);
                    }
                }

            }
        }

    }
}
