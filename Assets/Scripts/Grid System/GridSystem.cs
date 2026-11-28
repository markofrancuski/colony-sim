#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace GridSystem
{
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    [RequireComponent(typeof(MeshCollider))]
    public class GridSystem : MonoBehaviour
    {
        public Vector2Int GridSize;
        public float CellSize = 1f;

        public Grid Grid;

        public LayerMask LayerMask;

        [SerializeField] private MeshFilter _meshFilter;
        [SerializeField] private MeshRenderer _meshRenderer;
        [SerializeField] private MeshCollider _meshCollider;
        private Mesh _mesh;

        private Vector3[] _vertices;
        private int[] _triangles;

        public float NoiseScale = 0.3f;
        public float MaxTerrainHeight = 2f;
        public string TerrainSeedName = "seed";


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

            Grid = new Grid(GridSize.x, GridSize.y, CellSize, TerrainSeedName);
            Grid.GenerateHeights(NoiseScale, MaxTerrainHeight);
            Grid.Initialize();

            GenerateMesh();
            UpdateMesh();
        }

        private void Update()
        {
            TestInput();
        }

        private void TestInput()
        {
         
            Ray camRay = Camera.main.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;
            Physics.Raycast(camRay, out hit,  Mathf.Infinity, LayerMask);

            if (hit.collider ==  null)
            {
                currentlyHovored = Vector2Int.zero;
                IsHit = false;
                return;
            }
            IsHit = Grid.TryWorldPositionToCell(hit.point, out Vector2Int cell);
            if (IsHit)
            {
                currentlyHovored = cell;
            }
        }

        private void GenerateMesh()
        {
            _vertices = new Vector3[(GridSize.x + 1) * (GridSize.y + 1)];

            for (int i = 0, z = 0; z <= GridSize.y; z++)
            {
                for (int x = 0; x <= GridSize.x; x++)
                {
                    float height = Grid.CornerHeights[x, z];
                    _vertices[i] = new Vector3(x * CellSize, height, z * CellSize);
                    i++;
                }
            }

            _triangles = new int[GridSize.x * GridSize.y * 6];

            int vert = 0;
            int tris = 0;

            for (int z = 0; z < GridSize.y; z++)
            {
                for (int x = 0; x < GridSize.x; x++)
                {

                    _triangles[tris + 0] = vert + 0;
                    _triangles[tris + 1] = vert + GridSize.x + 1;
                    _triangles[tris + 2] = vert + 1;
                    _triangles[tris + 3] = vert + 1;
                    _triangles[tris + 4] = vert + GridSize.x + 1;
                    _triangles[tris + 5] = vert + GridSize.x + 2;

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
            _mesh.triangles = _triangles;

            _mesh.RecalculateBounds();
            _mesh.RecalculateNormals();

            _meshFilter.sharedMesh = _mesh;

            _meshCollider.sharedMesh = null;
            _meshCollider.sharedMesh = _mesh;
        }

        private Vector2Int currentlyHovored = Vector2Int.zero;
        bool IsHit = false;

#if UNITY_EDITOR
        [Space(20), Header("Gizmos:")]
        public bool ShouldDrawGizmos = false;
        [Space]
        public bool ShouldDrawCenters = false;
        public float CenterGizmoSize = 1f;
        [Space]
        public bool ShouldDrawVertices = false;
        public float VerticesGizmoSize = 0.5f;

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
                    for (int i = 0; i < GridSize.x; i++)
                    {
                        for (int j = 0; j < GridSize.y; j++)
                        {
                            if (i == currentlyHovored.x && j == currentlyHovored.y && IsHit)
                            {
                                Gizmos.color = Color.yellowNice;
                                Gizmos.DrawSphere(Grid.Cells[i, j].Position, CenterGizmoSize);
                                Handles.Label(Grid.Cells[i, j].Position + Vector3.up * 0.5f, Grid.Cells[i, j].ToString());
                                Gizmos.color = Color.grey;
                                continue;
                            }
                            Gizmos.color = Color.aliceBlue;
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
                        Gizmos.color = Color.plum;
                        Gizmos.DrawSphere(_vertices[i], VerticesGizmoSize);
                    }
                }
            }
        }
#endif

    }
}