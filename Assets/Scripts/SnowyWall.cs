using System.Collections.Generic;
using UnityEngine;

/// <summary>Snow caps and timber windows on the exposed faces of village walls.</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class SnowyWall : MonoBehaviour
{
    [SerializeField] private Material snow, timber, windows;
    private static readonly Dictionary<int, Mesh[]> Cache = new Dictionary<int, Mesh[]>();
    private static readonly Vector3[] Directions = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
    private readonly List<GameObject> details = new List<GameObject>();
    private bool configured;

    private void Start()
    {
        if (!configured) SetNeighbors(0);
    }

    public void SetNeighbors(int mask)
    {
        configured = true;
        foreach (GameObject detail in details) if (detail != null) Destroy(detail);
        details.Clear();
        int x = (Mathf.RoundToInt(transform.position.x / 2f) % 2 + 2) % 2;
        int z = (Mathf.RoundToInt(transform.position.z / 2f) % 2 + 2) % 2;
        int key = (mask & 255) | (x << 8) | (z << 9);
        if (!Cache.TryGetValue(key, out Mesh[] meshes) || meshes[0] == null)
            Cache[key] = meshes = Build(mask, x, z, GetComponent<MeshFilter>().sharedMesh);
        AddDetail("Snow cap", meshes[0], snow);
        AddDetail("Timber framing", meshes[1], timber);
        AddDetail("Lit windows", meshes[2], windows);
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

    private static float SnowHeight(int tx, int tz, float x, float z)
    {
        float u = (tx + x) * Mathf.PI, v = (tz + z) * Mathf.PI;
        return .055f + .016f * Mathf.Sin(u + .7f * Mathf.Sin(v))
            + .011f * Mathf.Cos(2f * v + u) + .006f * Mathf.Sin(3f * u - 2f * v);
    }

    private static Mesh[] Build(int mask, int tx, int tz, Mesh cube)
    {
        const int steps = 16;
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        for (int z = 0; z <= steps; z++)
        for (int x = 0; x <= steps; x++)
        {
            float u = (float)x / steps - .5f, v = (float)z / steps - .5f;
            vertices.Add(new Vector3(u, .5f + SnowHeight(tx, tz, u, v), v));
            if (x == steps || z == steps) continue;
            int a = z * (steps + 1) + x, b = a + steps + 1;
            indices.AddRange(new[] { a, b, b + 1, a, b + 1, a + 1 });
        }
        Vector3[] corners = { new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f),
            new Vector3(.5f, 0, .5f), new Vector3(-.5f, 0, .5f) };
        int[] bits = { 8, 1, 4, 2 };
        for (int side = 0; side < 4; side++)
        {
            if ((mask & bits[side]) != 0) continue;
            int start = vertices.Count;
            Vector3 outward = (corners[side] + corners[(side + 1) % 4]).normalized;
            for (int row = 0; row <= 2; row++)
            for (int i = 0; i <= steps; i++)
            {
                Vector3 p = Vector3.Lerp(corners[side], corners[(side + 1) % 4], (float)i / steps);
                float h = SnowHeight(tx, tz, p.x, p.z);
                float wobble = .5f + .5f * Mathf.Sin((tx + p.x) * Mathf.PI * 4f + (tz + p.z) * Mathf.PI * 6f);
                if (row == 0) p.y = .5f + h;
                else if (row == 1) { p += outward * .009f; p.y = .5f + h * .30f; }
                else { p += outward * .012f; p.y = .5f - .012f - .042f * wobble; }
                vertices.Add(p);
                if (row == 2 || i == steps) continue;
                int a = start + row * (steps + 1) + i, b = a + steps + 1;
                indices.AddRange(new[] { a, b + 1, b, a, a + 1, b + 1 });
            }
        }
        // Shallow snow banks collect at the foot of exposed walls.
        int[] before = { 2, 8, 1, 4 }, after = { 1, 4, 2, 8 };
        int[] beforeDiagonal = { 128, 64, 16, 32 }, afterDiagonal = { 64, 16, 32, 128 };
        for (int side = 0; side < 4; side++)
        {
            if ((mask & bits[side]) != 0) continue;
            int start = vertices.Count;
            Vector3 outward = (corners[side] + corners[(side + 1) % 4]).normalized;
            for (int row = 0; row <= 3; row++)
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Vector3 p = Vector3.Lerp(corners[side], corners[(side + 1) % 4], t);
                float taper = 1f;
                if ((mask & before[side]) == 0 || (mask & beforeDiagonal[side]) != 0)
                    taper *= Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .18f));
                if ((mask & after[side]) == 0 || (mask & afterDiagonal[side]) != 0)
                    taper *= Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - t) / .18f));
                float drift = SnowHeight(tx, tz, p.x, p.z);
                float r = row / 3f;
                p += outward * (r * (.08f + drift * 1.6f) * taper);
                p.y = -.335f + (1 - Mathf.SmoothStep(0, 1, r)) * (.024f + drift * .55f) * taper;
                vertices.Add(p);
                if (row == 3 || i == steps) continue;
                int a = start + row * (steps + 1) + i, b = a + steps + 1;
                indices.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
            }
        }
        var cap = new Mesh { name = "Village snow cap", hideFlags = HideFlags.HideAndDontSave };
        cap.SetVertices(vertices);
        cap.SetTriangles(indices, 0);
        cap.RecalculateNormals();
        Vector3[] normals = cap.normals;
        var tangents = new Vector4[normals.Length];
        for (int i = 0; i < normals.Length; i++)
        {
            Vector3 t = Vector3.Cross(Mathf.Abs(normals[i].y) > .9f ? Vector3.forward : Vector3.up, normals[i]).normalized;
            tangents[i] = new Vector4(t.x, t.y, t.z, 1);
        }
        cap.tangents = tangents;
        cap.RecalculateBounds();

        var wood = new List<CombineInstance>();
        var glass = new List<CombineInstance>();
        for (int side = 0; side < 4; side++)
        {
            if ((mask & (1 << side)) != 0) continue;
            Vector3 n = Directions[side];
            Quaternion rotation = Quaternion.LookRotation(n, Vector3.up);
            Vector3 right = rotation * Vector3.right;
            void Box(List<CombineInstance> list, float u, float y, float depth, float w, float h, float d)
            {
                Vector3 p = n * depth + right * u + Vector3.up * y;
                list.Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(p, rotation, new Vector3(w, h, d)) });
            }
            Box(wood, 0, -.37f, .505f, 1, .045f, .025f);
            Box(wood, 0, .33f, .505f, 1, .05f, .025f);
            Box(wood, -.46f, 0, .51f, .055f, .75f, .035f);
            Box(wood, .46f, 0, .51f, .055f, .75f, .035f);
            if ((tx + tz + side) % 3 == 0)
            {
                Box(wood, 0, 0, .51f, .045f, .66f, .03f);
                continue;
            }
            Box(glass, 0, -.01f, .518f, .40f, .25f, .018f);
            Box(wood, -.23f, -.01f, .53f, .055f, .34f, .04f);
            Box(wood, .23f, -.01f, .53f, .055f, .34f, .04f);
            Box(wood, 0, .15f, .53f, .51f, .045f, .04f);
            Box(wood, 0, -.17f, .54f, .54f, .055f, .07f);
            Box(wood, 0, -.01f, .535f, .025f, .26f, .035f);
            Box(wood, 0, -.01f, .535f, .40f, .025f, .035f);
        }
        Mesh Combine(List<CombineInstance> parts, string name)
        {
            if (parts.Count == 0) return null;
            var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            return mesh;
        }
        return new[] { cap, Combine(wood, "Village timber"), Combine(glass, "Village windows") };
    }
}
