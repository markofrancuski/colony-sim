using UnityEngine;

namespace GridSystem
{
    public class BuildingPlacer : MonoBehaviour
    {
        public bool IsBuildingActive;

        // Will be some interface later?
        public GameObject BuildingPrefab;

        [InspectorReadOnly] public GridGenerator GridSystem;

        void Start()
        {
            GridSystem = ServiceLocator.Get<GridGenerator>();
            if(GridSystem == null)
            {
                Debug.LogError($"Missing reference of {typeof(GridGenerator)}");
                return;
            }
        }

        void Update()
        {
            if (!GridSystem)
            {
                return;
            }

            if (!IsBuildingActive)
            {
                return;
            }

            if (!GridSystem.IsCellHit)
            {
                return;
            }

            if (!Input.GetMouseButtonUp(0))
            {
                return;
            }
            Place();
        }

        private void Place()
        {
            bool isDone = GridSystem.Grid.TryOccupyCell(GridSystem.HitCellPosition, GridSystem.TerrainRulesSettings);
            if (!isDone)
            {
                return;
            }


            GameObject placingObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Vector3 position = GridSystem.Grid.CellToWorldPosition(GridSystem.HitCellPosition);
            placingObject.transform.SetPositionAndRotation(position, Quaternion.identity);
        }
    }
}
