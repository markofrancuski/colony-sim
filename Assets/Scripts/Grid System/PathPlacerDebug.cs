using UnityEngine;

namespace GridSystem.Pathfinding
{
    public class PathPlacerDebug : MonoBehaviour
    {

        public bool IsActive;

        public Vector2Int StartPos;
        public Vector2Int GoalPos;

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
                StartPos = GridSystem.HitCellPosition;
                GridSystem.PathFinding.GetPath(StartPos, GoalPos);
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

            foreach (GridCell cell in GridSystem.PathFinding.VisitedCells)
            {
                Gizmos.DrawSphere(cell.Position, 0.15f);
            }
        }

    }
}
