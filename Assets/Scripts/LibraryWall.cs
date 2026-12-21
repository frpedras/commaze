using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Bookcases on exposed maze faces. Shared meshes keep the shelves inexpensive to draw.</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class LibraryWall : MonoBehaviour
{
    [SerializeField] private Material shelves, brass;
    [SerializeField] private Material[] bookColors;
    private static readonly Dictionary<int, Mesh[]> Cache = new Dictionary<int, Mesh[]>();
    private static readonly Vector3[] Directions = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
    private readonly List<GameObject> details = new List<GameObject>();
    private bool configured;

    private void Awake()
    {
        // Extend the bookcases from the floor to the library ceiling.
        transform.position += Vector3.up;
        Vector3 scale = transform.localScale;
        scale.y = 5f;
        transform.localScale = scale;
    }

    private void Start() { if (!configured) SetNeighbors(0); }

    public void SetNeighbors(int mask)
    {
        configured = true;
        foreach (var detail in details) if (detail != null) Destroy(detail);
        details.Clear();
        int x = Mathf.RoundToInt(transform.position.x / 2f);
        int z = Mathf.RoundToInt(transform.position.z / 2f);
        int variant = ((x * 3 + z * 5) & 3);
        int key = (mask & 15) | (variant << 4);
        if (!Cache.TryGetValue(key, out var meshes) || meshes == null || meshes.Length != 7)
            Cache[key] = meshes = Build(mask, variant, GetComponent<MeshFilter>().sharedMesh);
        AddDetail("Walnut shelves", meshes[0], shelves);
        AddDetail("Gilt edging", meshes[1], brass);
        for (int i = 0; i < 5; i++)
            if (bookColors != null && i < bookColors.Length) AddDetail("Leather bindings " + i, meshes[i + 2], bookColors[i]);
    }

    private void AddDetail(string label, Mesh mesh, Material material)
    {
        if (mesh == null || material == null) return;
        var go = new GameObject(label);
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        details.Add(go);
    }

    private static Mesh[] Build(int mask, int variant, Mesh cube)
    {
        var parts = new List<CombineInstance>[7];
        for (int i = 0; i < parts.Length; i++) parts[i] = new List<CombineInstance>();
        var random = new System.Random(9341 + variant * 171);
        for (int side = 0; side < 4; side++)
        {
            if ((mask & (1 << side)) != 0) continue;
            Vector3 n = Directions[side];
            Quaternion rotation = Quaternion.LookRotation(n, Vector3.up);
            Vector3 right = rotation * Vector3.right;
            void Box(int group, float u, float y, float depth, float w, float h, float d, float lean = 0)
            {
                Vector3 p = n * depth + right * u + Vector3.up * y;
                parts[group].Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(p,
                    rotation * Quaternion.Euler(0, 0, lean), new Vector3(w, h, d)) });
            }
            Box(0, -.468f, 0, .51f, .064f, .94f, .055f);
            Box(0, .468f, 0, .51f, .064f, .94f, .055f);
            Box(0, 0, .435f, .52f, 1, .075f, .075f);
            Box(0, 0, -.43f, .52f, 1, .075f, .075f);
            Box(1, 0, .392f, .554f, .94f, .012f, .014f);
            Box(1, 0, -.386f, .554f, .94f, .012f, .014f);
            foreach (float post in new[] { -.468f, .468f })
            {
                Box(1, post, 0, .545f, .012f, .77f, .016f);
                Box(1, post, .335f, .55f, .055f, .024f, .023f);
            }
            for (int row = 0; row < 5; row++)
            {
                float bottom = -.38f + row * .16f;
                Box(0, 0, bottom - .012f, .53f, .90f, .032f, .072f);
                Box(1, 0, bottom - .018f, .569f, .89f, .008f, .012f);
                float u = -.423f;
                while (u < .39f)
                {
                    float width = .036f + (float)random.NextDouble() * .035f;
                    if (u + width > .425f) break;
                    float h = .10f + (float)random.NextDouble() * .038f;
                    int color = 2 + random.Next(5);
                    float center = u + width * .5f;
                    Box(color, center, bottom + h * .5f, .526f, width * .91f, h, .057f);
                    if (width > .043f)
                    {
                        Box(1, center, bottom + h * .20f, .557f, width * .75f, .006f, .008f);
                        Box(1, center, bottom + h * .80f, .557f, width * .75f, .006f, .008f);
                    }
                    u += width + .004f + (float)random.NextDouble() * .004f;
                }
            }
        }
        var result = new Mesh[7];
        for (int i = 0; i < result.Length; i++)
        {
            if (parts[i].Count == 0) continue;
            var mesh = new Mesh { name = "Library bookcase", hideFlags = HideFlags.HideAndDontSave };
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.CombineMeshes(parts[i].ToArray(), true, true);
            result[i] = mesh;
        }
        return result;
    }
}
