using GridSystem.Pathfinding;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif
namespace GridSystem
{
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(MeshCollider))]
    public class GridGenerator : MonoBehaviour
    {
        [Header("Grid Settings: ")]
        public Vector2Int GridSize = new Vector2Int(10, 10);
        public float CellSize = 1f;
        public Grid Grid;

        public LayerMask LayerMask;

        [SerializeField] private MeshFilter _meshFilter;
        [SerializeField] private MeshRenderer _meshRenderer;
        [SerializeField] private MeshCollider _meshCollider;
        private Mesh _mesh;

        private Vector3[] _vertices;
        private int[] _triangles;
        private Color[] _vertexColors;

        [Header("Terrain Settings")]
        public string TerrainSeedName = "seed";
        [SerializeField] private WorldGenerationPreset _worldPreset;
        // The preset whose Changed event we are currently subscribed to.
        private WorldGenerationPreset _subscribedPreset;
        [field: SerializeField] public TerrainRulesSettings TerrainRulesSettings
        {
            get; private set;
        }

        [Tooltip("Play mode only: rebuild the terrain whenever a value changes in the Inspector.")]
        public bool RegenerateOnInspectorChange = true;
        private bool _isRegenerationRequested = false;

        public PathFinder PathFinding { get; private set; }

        public void Start()
        {
            if (_meshRenderer == null)
            {
                _meshRenderer = GetComponent<MeshRenderer>();
            }
            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
            }
            if (_meshCollider == null)
            {
                _meshCollider = GetComponent<MeshCollider>();
            }

            _mesh = new Mesh();
            _mesh.name = "Terrain Mesh";

            RegenerateTerrain();
        }

        private void Update()
        {
            SubscribeToPreset();

            if (_isRegenerationRequested)
            {
                _isRegenerationRequested = false;
                RegenerateTerrain();
            }

            TryGetCellUnderPointer();
        }
        // Called by the Editor whenever a value changes in the Inspector.
        // Only sets a flag: Unity does not allow mesh/collider changes inside OnValidate,
        // so the actual regeneration happens in the next Update.
        private void OnValidate()
        {
            RequestRegeneration();
        }

        private void OnEnable()
        {
            SubscribeToPreset();
        }

        private void OnDisable()
        {
            UnsubscribeFromPreset();
        }

        // Keeps the subscription on the preset that is currently assigned, even if it was
        // swapped in the Inspector. Cheap enough to call every frame.
        private void SubscribeToPreset()
        {
            if (_subscribedPreset == _worldPreset)
            {
                return;
            }

            UnsubscribeFromPreset();

            if (_worldPreset != null)
            {
                _worldPreset.Changed += RequestRegeneration;
                _subscribedPreset = _worldPreset;
            }
        }

        // Unsubscribes from the preset we actually subscribed to, not from the assigned one.
        private void UnsubscribeFromPreset()
        {
            if (_subscribedPreset != null)
            {
                _subscribedPreset.Changed -= RequestRegeneration;
                _subscribedPreset = null;
            }
        }

        // Builds a new Grid from the current Inspector values and rebuilds the mesh from it.
        private void RegenerateTerrain()
        {
            if (_worldPreset == null)
            {
                Debug.LogError("World preset is missing. Assign one to the GridSystem component.", this);
                return;
            }

            Grid = new Grid(GridSize.x, GridSize.y, CellSize, TerrainSeedName);
            Grid.GenerateHeights(_worldPreset.Terrain);
            Grid.Initialize(_worldPreset.TerrainClassification);

            GenerateMesh();
            UpdateMesh();

            PathFinding = new PathFinder(Grid);
        }

        [field:SerializeField, InspectorReadOnly] public bool IsCellHit { get; private set; } = false;
        [field:SerializeField, InspectorReadOnly] public Vector2Int HitCellPosition { get; private set; }

        private void TryGetCellUnderPointer()
        {
            // No terrain yet, e.g. when no world preset is assigned.
            if (Grid == null)
            {
                return;
            }

            Ray camRay = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            Physics.Raycast(camRay, out hit, Mathf.Infinity, LayerMask);

            if (hit.collider == null)
            {
                IsCellHit = false;
                return;
            }
            IsCellHit = Grid.TryWorldPositionToCell(hit.point, out Vector2Int cell);
            if (IsCellHit)
            {
                HitCellPosition = cell;
            }
        }

        private void GenerateMesh()
        {
            _vertices = new Vector3[(Grid.Size.x + 1) * (Grid.Size.y + 1)];
            _vertexColors = new Color[(Grid.Size.x + 1) * (Grid.Size.y + 1)];

            for (int i = 0, z = 0; z <= Grid.Size.y; z++)
            {
                for (int x = 0; x <= Grid.Size.x; x++)
                {
                    float height = Grid.CornerHeights[x, z];
                    _vertices[i] = new Vector3(x * CellSize, height, z * CellSize);
                    _vertexColors[i] = GetVertexColor(x, z);
                    i++;
                }
            }

            _triangles = new int[Grid.Size.x * Grid.Size.y * 6];

            int vert = 0;
            int tris = 0;

            for (int z = 0; z < Grid.Size.y; z++)
            {
                for (int x = 0; x < Grid.Size.x; x++)
                {

                    _triangles[tris + 0] = vert + 0;
                    _triangles[tris + 1] = vert + Grid.Size.x + 1;
                    _triangles[tris + 2] = vert + 1;
                    _triangles[tris + 3] = vert + 1;
                    _triangles[tris + 4] = vert + Grid.Size.x + 1;
                    _triangles[tris + 5] = vert + Grid.Size.x + 2;

                    vert++;
                    tris += 6;
                }
                vert++;
            }
        }

        private void UpdateMesh()
        {
            _mesh.Clear();
            _mesh.vertices = _vertices;
            _mesh.colors = _vertexColors;
            _mesh.triangles = _triangles;

            _mesh.RecalculateBounds();
            _mesh.RecalculateNormals();

            _meshFilter.sharedMesh = _mesh;

            _meshCollider.sharedMesh = null;
            _meshCollider.sharedMesh = _mesh;
        }

        private Color GetVertexColor(int cornerX, int cornerZ)
        {
            Color colorSum = Color.clear;
            int neighborCellCount = 0;

            // Bottom left cell is valid.
            if (Grid.IsCellInside(cornerX - 1, cornerZ - 1))
            {
                neighborCellCount++;
                colorSum += CellTypeColors.GetColor(Grid.Cells[cornerX - 1, cornerZ - 1].Type);
            }

            // Bottom right cell is valid.
            if (Grid.IsCellInside(cornerX, cornerZ - 1))
            {
                neighborCellCount++;
                colorSum += CellTypeColors.GetColor(Grid.Cells[cornerX , cornerZ - 1].Type);
            }

            // Top left cell is valid
            if (Grid.IsCellInside(cornerX - 1, cornerZ ))
            {
                neighborCellCount++;
                colorSum += CellTypeColors.GetColor(Grid.Cells[cornerX - 1, cornerZ].Type);
            }

            // Top Right cell is valid
            if (Grid.IsCellInside(cornerX, cornerZ))
            {
                neighborCellCount++;
                colorSum += CellTypeColors.GetColor(Grid.Cells[cornerX , cornerZ].Type);
            }

            return colorSum / neighborCellCount;
        }

        private void RequestRegeneration()
        {
            if (Application.isPlaying && RegenerateOnInspectorChange)
            {
                _isRegenerationRequested = true;
            }
        }


#if UNITY_EDITOR

        [Space(20), Header("Gizmos:")]
        public bool ShouldDrawGizmos = false;
        [Space]
        public bool ShouldDrawCenters = false;
        public float CenterGizmoSize = 0.1f;
        [Space]
        public bool ShouldDrawVertices = false;
        public float VerticesGizmoSize = 0.05f;

        GUIStyle style = new GUIStyle();
        private string GetCellDebugText(int x, int z)
        {
            return Grid.Cells[x, z].ToString() +
                "\n" +
                $"Walkable: {Grid.IsWalkable(x,z)}\n" +
                $"Cost: {Grid.GetMovementCost(x, z, TerrainRulesSettings):F2}\n" +
                $"CanBuild: {Grid.CanBuild(x, z, TerrainRulesSettings)}";
        }
        private void OnDrawGizmos()
        {
            if (!ShouldDrawGizmos)
            {
                return;
            }
            if (ShouldDrawCenters)
            {
                if (Grid != null && Grid.Cells != null)
                {
                    for (int i = 0; i < Grid.Size.x; i++)
                    {
                        for (int j = 0; j < Grid.Size.y; j++)
                        {
                            Gizmos.color = CellTypeColors.GetColor(Grid.Cells[i, j].Type);

                            if (i == HitCellPosition.x && j == HitCellPosition.y && IsCellHit)
                            {
                                style.normal.textColor = Gizmos.color;
                                Gizmos.DrawWireSphere(Grid.Cells[i, j].Position, CenterGizmoSize * 2);
                                Handles.Label(Grid.Cells[i, j].Position + Vector3.up * 0.75f, GetCellDebugText(i, j), style);
                                continue;
                            }
                            Gizmos.DrawSphere(Grid.Cells[i, j].Position, CenterGizmoSize);
                        }
                    }
                }
            }

            if (ShouldDrawVertices)
            {
                if (_vertices != null && _vertices.Length > 0)
                {
                    for (int i = 0; i < _vertices.Length; i++)
                    {
                        Gizmos.color = Color.red;
                        Gizmos.DrawSphere(_vertices[i], VerticesGizmoSize);
                    }
                }
            }
        }
       
#endif

    }
}