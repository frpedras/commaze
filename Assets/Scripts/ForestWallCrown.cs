using System.Collections.Generic;
using UnityEngine;

/// <summary>Rounds exposed Forest wall edges while keeping adjoining tiles seamless.</summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter))]
public sealed class ForestWallCrown : MonoBehaviour
{
    private const int Period = 2;
    private const int Steps = 48;
    private const float CornerRadius = .11f, RimRadius = .075f, RimDrop = .045f;
    // Neighbor bits run east, west, north, south, northeast, northwest, southeast, southwest.
    private const int East = 1, West = 2, North = 4, South = 8;
    private const int NE = 16, NW = 32, SE = 64, SW = 128;
    private static readonly Dictionary<int, Mesh> Crowns = new Dictionary<int, Mesh>();
    private static readonly float[,,] Heights = new float[Period, Period, (Steps + 1) * (Steps + 1)];
    private static readonly bool[,] HeightsReady = new bool[Period, Period];
    private MeshFilter filter;
    private Mesh original;
    private static Texture2D stoneMap;
    private Vector2Int tile;
    private int neighbors;

    private void OnEnable()
    {
        if (!gameObject.scene.IsValid()) return;
        filter = GetComponent<MeshFilter>();
        original = filter.sharedMesh;
        if (stoneMap == null)
            stoneMap = GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_StoneMap") as Texture2D;
        Apply();
    }

    private void Update()
    {
        // Refresh the preview if a wall is moved in the editor.
        if (!Application.isPlaying && filter != null && TileAt(transform.position) != tile)
            Apply();
    }

    private void OnDisable()
    {
        if (filter != null) filter.sharedMesh = original;
        filter = null;
    }

    private static Vector2Int TileAt(Vector3 position)
    {
        return new Vector2Int(Mod(Mathf.RoundToInt(position.x / 2f), Period),
            Mod(Mathf.RoundToInt(position.z / 2f), Period));
    }

    private void Apply()
    {
        tile = TileAt(transform.position);
        int key = neighbors | (tile.x << 8) | (tile.y << 10);
        if (!Crowns.TryGetValue(key, out Mesh mesh) || mesh == null)
            Crowns[key] = mesh = BuildCrown(tile.x, tile.y, neighbors);
        filter.sharedMesh = mesh;
    }

    public void SetNeighbors(int mask)
    {
        neighbors = mask;
        if (filter != null) Apply();
    }

    private static bool Has(int mask, int bit) => (mask & bit) != 0;

    private static int Mod(int value, int modulus) => (value % modulus + modulus) % modulus;

    private static float Hash(int x, int z, int salt)
    {
        unchecked
        {
            uint h = (uint)((x ^ salt) * 374761393 + z * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return (h ^ (h >> 16)) / 4294967296f;
        }
    }

    private static float Noise(float u, float v, int frequency, int salt)
    {
        float x = u * frequency, z = v * frequency;
        int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
        float fx = x - ix, fz = z - iz;
        fx = fx * fx * (3f - 2f * fx);
        fz = fz * fz * (3f - 2f * fz);
        float a = Hash(Mod(ix, frequency), Mod(iz, frequency), salt);
        float b = Hash(Mod(ix + 1, frequency), Mod(iz, frequency), salt);
        float c = Hash(Mod(ix, frequency), Mod(iz + 1, frequency), salt);
        float d = Hash(Mod(ix + 1, frequency), Mod(iz + 1, frequency), salt);
        return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fz);
    }

    private static float Fbm(float u, float v, int salt)
    {
        return Noise(u, v, 4, salt) * .43f + Noise(u, v, 9, salt + 1) * .27f
            + Noise(u, v, 21, salt + 2) * .17f + Noise(u, v, 48, salt + 3) * .09f
            + Noise(u, v, 113, salt + 4) * .04f;
    }

    private static float Height(int tileX, int tileZ, float x, float z)
    {
        // Follow the same warped cells as the four-unit fieldstone texture.
        float u = (tileX + x) * .5f, v = -(tileZ + z) * .5f;
        float px = (u + (Fbm(u, v, 71) - .5f) * .045f) * 7f;
        float pz = (v + (Fbm(u, v, 83) - .5f) * .045f) * 8f;
        int ix = Mathf.FloorToInt(px), iz = Mathf.FloorToInt(pz);
        float first = float.MaxValue, second = float.MaxValue, stone = 0f;
        for (int dz = -2; dz <= 2; dz++)
        for (int dx = -2; dx <= 2; dx++)
        {
            int cx = ix + dx, cz = iz + dz;
            int hx = Mod(cx, 7), hz = Mod(cz, 8);
            float sx = cx + .17f + .66f * Hash(hx, hz, 31);
            float sz = cz + .17f + .66f * Hash(hx, hz, 53);
            float d = (px - sx) * (px - sx) + (pz - sz) * (pz - sz);
            if (d < first)
            {
                second = first;
                first = d;
                stone = Hash(hx, hz, 101);
            }
            else if (d < second) second = d;
        }
        float edge = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.015f, .32f,
            Mathf.Sqrt(second) - Mathf.Sqrt(first)));
        return .43f + stone * .115f + edge * .045f;
    }

    private static float SampleHeight(int tx, int tz, Vector2 p)
    {
        int stride = Steps + 1;
        if (!HeightsReady[tx, tz])
        {
            for (int z = 0; z <= Steps; z++)
            for (int x = 0; x <= Steps; x++)
                Heights[tx, tz, z * stride + x] = Height(tx, tz, (float)x / Steps - .5f, (float)z / Steps - .5f);
            HeightsReady[tx, tz] = true;
        }
        float u = Mathf.Clamp01(p.x + .5f) * Steps, v = Mathf.Clamp01(p.y + .5f) * Steps;
        int x0 = Mathf.Min(Mathf.FloorToInt(u), Steps - 1), z0 = Mathf.Min(Mathf.FloorToInt(v), Steps - 1);
        float a = Mathf.Lerp(Heights[tx, tz, z0 * stride + x0], Heights[tx, tz, z0 * stride + x0 + 1], u - x0);
        float b = Mathf.Lerp(Heights[tx, tz, (z0 + 1) * stride + x0], Heights[tx, tz, (z0 + 1) * stride + x0 + 1], u - x0);
        return Mathf.Lerp(a, b, v - z0);
    }

    private static bool RoundCorner(int mask, float sx, float sz)
    {
        int diagonal = sx > 0 ? (sz > 0 ? NE : SE) : (sz > 0 ? NW : SW);
        // Diagonally touching walls must retain their shared corner.
        return !Has(mask, sx > 0 ? East : West) && !Has(mask, sz > 0 ? North : South)
            && !Has(mask, diagonal);
    }

    private static Vector2 RoundPoint(Vector2 p, int mask)
    {
        float sx = p.x < 0 ? -1f : 1f, sz = p.y < 0 ? -1f : 1f;
        if (!RoundCorner(mask, sx, sz)) return p;
        Vector2 center = new Vector2(sx, sz) * (.5f - CornerRadius);
        Vector2 delta = p - center;
        if (delta.x * sx > 0 && delta.y * sz > 0 && delta.sqrMagnitude > CornerRadius * CornerRadius)
            return center + delta.normalized * CornerRadius;
        return p;
    }

    private static void Segment(Vector2 p, Vector2 a, Vector2 b, Vector2 normal,
        ref float distance, ref Vector2 outward)
    {
        Vector2 delta = b - a;
        Vector2 closest = a + delta * Mathf.Clamp01(Vector2.Dot(p - a, delta) / delta.sqrMagnitude);
        Vector2 offset = closest - p;
        float d = offset.magnitude;
        if (d >= distance) return;
        distance = d;
        outward = d > .0001f ? offset / d : normal;
    }

    private static void Arc(Vector2 p, int mask, float sx, float sz, ref float distance, ref Vector2 outward)
    {
        if (!RoundCorner(mask, sx, sz)) return;
        Vector2 center = new Vector2(sx, sz) * (.5f - CornerRadius);
        Vector2 delta = p - center;
        if (delta.x * sx <= 0 || delta.y * sz <= 0) return;
        float d = Mathf.Abs(delta.magnitude - CornerRadius);
        if (d < distance)
        {
            distance = d;
            outward = delta.normalized;
        }
    }

    // Include nearby exposed edges so the bevel continues across tile boundaries.
    private static float Boundary(Vector2 p, int mask, out Vector2 outward)
    {
        float d = float.MaxValue;
        outward = Vector2.up;
        float sw = RoundCorner(mask, -1, -1) ? CornerRadius : 0f;
        float nw = RoundCorner(mask, -1, 1) ? CornerRadius : 0f;
        float se = RoundCorner(mask, 1, -1) ? CornerRadius : 0f;
        float ne = RoundCorner(mask, 1, 1) ? CornerRadius : 0f;
        if (!Has(mask, South)) Segment(p, new Vector2(-.5f + sw, -.5f), new Vector2(.5f - se, -.5f), Vector2.down, ref d, ref outward);
        if (!Has(mask, North)) Segment(p, new Vector2(-.5f + nw, .5f), new Vector2(.5f - ne, .5f), Vector2.up, ref d, ref outward);
        if (!Has(mask, West)) Segment(p, new Vector2(-.5f, -.5f + sw), new Vector2(-.5f, .5f - nw), Vector2.left, ref d, ref outward);
        if (!Has(mask, East)) Segment(p, new Vector2(.5f, -.5f + se), new Vector2(.5f, .5f - ne), Vector2.right, ref d, ref outward);
        Arc(p, mask, -1, -1, ref d, ref outward); Arc(p, mask, -1, 1, ref d, ref outward);
        Arc(p, mask, 1, -1, ref d, ref outward); Arc(p, mask, 1, 1, ref d, ref outward);
        if (Has(mask, East) && !Has(mask, NE)) Segment(p, new Vector2(.5f, .5f), new Vector2(1.5f, .5f), Vector2.up, ref d, ref outward);
        if (Has(mask, East) && !Has(mask, SE)) Segment(p, new Vector2(.5f, -.5f), new Vector2(1.5f, -.5f), Vector2.down, ref d, ref outward);
        if (Has(mask, West) && !Has(mask, NW)) Segment(p, new Vector2(-1.5f, .5f), new Vector2(-.5f, .5f), Vector2.up, ref d, ref outward);
        if (Has(mask, West) && !Has(mask, SW)) Segment(p, new Vector2(-1.5f, -.5f), new Vector2(-.5f, -.5f), Vector2.down, ref d, ref outward);
        if (Has(mask, North) && !Has(mask, NE)) Segment(p, new Vector2(.5f, .5f), new Vector2(.5f, 1.5f), Vector2.right, ref d, ref outward);
        if (Has(mask, North) && !Has(mask, NW)) Segment(p, new Vector2(-.5f, .5f), new Vector2(-.5f, 1.5f), Vector2.left, ref d, ref outward);
        if (Has(mask, South) && !Has(mask, SE)) Segment(p, new Vector2(.5f, -1.5f), new Vector2(.5f, -.5f), Vector2.right, ref d, ref outward);
        if (Has(mask, South) && !Has(mask, SW)) Segment(p, new Vector2(-.5f, -1.5f), new Vector2(-.5f, -.5f), Vector2.left, ref d, ref outward);
        return d;
    }

    private static float RimOffset(float distance)
    {
        float t = Mathf.Clamp01(1f - distance / RimRadius);
        return RimDrop * (1f - Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)));
    }

    private static Vector2 ContactNormal(Vector2 p, int mask, Vector2 normal)
    {
        float sx = p.x < 0 ? -1f : 1f, sz = p.y < 0 ? -1f : 1f;
        int diagonal = sx > 0 ? (sz > 0 ? NE : SE) : (sz > 0 ? NW : SW);
        if (!Has(mask, diagonal) || Has(mask, sx > 0 ? East : West) || Has(mask, sz > 0 ? North : South))
            return normal;
        float distance = Vector2.Distance(p, new Vector2(sx, sz) * .5f);
        float blend = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distance / CornerRadius));
        return Vector2.Lerp(normal, new Vector2(sx, sz).normalized, blend).normalized;
    }

    private static float FaceDepth(int tx, int tz, Vector2 p, float y, Vector2 normal, float fade)
    {
        if (stoneMap == null || !stoneMap.isReadable) return 0f;
        float wx = (tx + p.x) * 2f, wz = (tz + p.y) * 2f, wy = 1f + y * 3f;
        // Match the World Stone shader's side projections.
        float u = Mathf.Abs(normal.x) > Mathf.Abs(normal.y) ? wz : wx;
        float h = stoneMap.GetPixelBilinear(u * .25f, wy * .25f).a;
        float joint = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.30f, .82f, h));
        return (.055f * joint + .012f * (1f - h)) * fade;
    }

    private static bool Continues(int mask, int cardinal, int diagonal)
        => Has(mask, cardinal) && !Has(mask, diagonal);

    private static Mesh BuildCrown(int tileX, int tileZ, int mask)
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var rimNormals = new List<Vector2>();
        var rimBlend = new List<float>();
        for (int z = 0; z <= Steps; z++)
        for (int x = 0; x <= Steps; x++)
        {
            Vector2 p = RoundPoint(new Vector2((float)x / Steps - .5f, (float)z / Steps - .5f), mask);
            float distance = Boundary(p, mask, out Vector2 normal);
            vertices.Add(new Vector3(p.x, SampleHeight(tileX, tileZ, p) - RimOffset(distance), p.y));
            rimNormals.Add(ContactNormal(p, mask, normal));
            rimBlend.Add(Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distance / RimRadius)));
            if (x < Steps && z < Steps)
            {
                int a = z * (Steps + 1) + x, b = a + Steps + 1;
                triangles.Add(a); triangles.Add(b); triangles.Add(b + 1);
                triangles.Add(a); triangles.Add(b + 1); triangles.Add(a + 1);
            }
        }
        int topCount = vertices.Count;
        Vector2[] corners =
        {
            new Vector2(-.5f, -.5f), new Vector2(.5f, -.5f),
            new Vector2(.5f, .5f), new Vector2(-.5f, .5f)
        };
        int[] sides = { South, East, North, West };
        bool[] continuesAtStart =
        {
            Continues(mask, West, SW), Continues(mask, South, SE),
            Continues(mask, East, NE), Continues(mask, North, NW)
        };
        bool[] continuesAtEnd =
        {
            Continues(mask, East, SE), Continues(mask, North, NE),
            Continues(mask, West, NW), Continues(mask, South, SW)
        };
        var faceNormals = new List<Vector3>();
        const int rows = 36;
        for (int side = 0; side < 4; side++)
        {
            if (Has(mask, sides[side])) continue;
            int start = vertices.Count;
            Vector2 sideNormal = new Vector2(corners[(side + 1) % 4].y - corners[side].y,
                corners[side].x - corners[(side + 1) % 4].x).normalized;
            Vector2 tangent = (corners[(side + 1) % 4] - corners[side]).normalized;
            var depths = new float[rows + 1, Steps + 1];
            var baseNormals = new Vector2[Steps + 1];
            var tops = new float[Steps + 1];
            for (int i = 0; i <= Steps; i++)
            {
                Vector2 p = RoundPoint(Vector2.Lerp(corners[side], corners[(side + 1) % 4], (float)i / Steps), mask);
                float distance = Boundary(p, mask, out Vector2 normal);
                baseNormals[i] = distance < .001f ? normal : sideNormal;
                tops[i] = SampleHeight(tileX, tileZ, p) - RimOffset(distance);
            }
            for (int row = 0; row <= rows; row++)
            for (int i = 0; i <= Steps; i++)
            {
                float t = (float)i / Steps;
                Vector2 p = RoundPoint(Vector2.Lerp(corners[side], corners[(side + 1) % 4], t), mask);
                Vector2 n = baseNormals[i];
                float y = Mathf.Lerp(-.5f, tops[i], (float)row / rows);
                float endFade = 1f;
                if (!continuesAtStart[side]) endFade *= Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .16f));
                if (!continuesAtEnd[side]) endFade *= Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - t) / .16f));
                float topFade = Mathf.SmoothStep(0, 1, Mathf.Clamp01((tops[i] - y) / .075f));
                float depth = FaceDepth(tileX, tileZ, p, y, sideNormal, endFade * topFade);
                depths[row, i] = depth;
                Vector2 displaced = p - n * depth;
                vertices.Add(new Vector3(displaced.x, y, displaced.y));
                rimNormals.Add(n);
                rimBlend.Add(0f);
                if (row < rows && i < Steps)
                {
                    int a = start + row * (Steps + 1) + i, b = a + Steps + 1;
                    triangles.Add(a); triangles.Add(b); triangles.Add(b + 1);
                    triangles.Add(a); triangles.Add(b + 1); triangles.Add(a + 1);
                }
            }
            for (int row = 0; row <= rows; row++)
            for (int i = 0; i <= Steps; i++)
            {
                int lo = Mathf.Max(0, i - 1), hi = Mathf.Min(Steps, i + 1);
                int down = Mathf.Max(0, row - 1), up = Mathf.Min(rows, row + 1);
                float ds = (depths[row, hi] - depths[row, lo]) / ((float)(hi - lo) / Steps);
                float dy = (depths[up, i] - depths[down, i]) / ((float)(up - down) / rows * (tops[i] + .5f));
                Vector2 p = RoundPoint(Vector2.Lerp(corners[side], corners[(side + 1) % 4], (float)i / Steps), mask);
                // A continuing face needs the same centered derivative on both tiles.
                // One-sided differences leave a visible lighting seam at the join.
                if ((i == 0 && continuesAtStart[side]) || (i == Steps && continuesAtEnd[side]))
                {
                    float y = Mathf.Lerp(-.5f, tops[i], (float)row / rows);
                    float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((tops[i] - y) / .075f));
                    const float epsilon = .005f;
                    ds = (FaceDepth(tileX, tileZ, p + tangent * epsilon, y, sideNormal, fade)
                        - FaceDepth(tileX, tileZ, p - tangent * epsilon, y, sideNormal, fade)) / (2f * epsilon);
                }
                Vector2 n = ContactNormal(p, mask, baseNormals[i]);
                Vector3 normal = new Vector3(n.x + tangent.x * ds, dy, n.y + tangent.y * ds).normalized;
                faceNormals.Add(normal);
            }
        }
        var mesh = new Mesh { name = "Forest rounded fieldstone", hideFlags = HideFlags.HideAndDontSave };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        Vector3[] normals = mesh.normals;
        for (int i = 0; i < normals.Length; i++)
        {
            Vector2 n = rimNormals[i];
            Vector3 sideNormal = new Vector3(n.x, 0f, n.y);
            normals[i] = i < topCount ? Vector3.Lerp(sideNormal, normals[i], rimBlend[i]).normalized : faceNormals[i - topCount];
        }
        mesh.normals = normals;
        // The world-projected surface shader still needs a tangent basis for its
        // bump normal. Generated meshes do not inherit one from the prefab.
        var tangents = new Vector4[normals.Length];
        for (int i = 0; i < normals.Length; i++)
        {
            Vector3 n = normals[i];
            Vector3 t = Vector3.Cross(Mathf.Abs(n.y) > .9f ? Vector3.forward : Vector3.up, n).normalized;
            tangents[i] = new Vector4(t.x, t.y, t.z, 1f);
        }
        mesh.tangents = tangents;
        mesh.RecalculateBounds();
        return mesh;
    }

#if UNITY_EDITOR
    [UnityEditor.InitializeOnLoadMethod]
    private static void RegisterCleanup()
    {
        UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += ClearMeshes;
    }

    private static void ClearMeshes()
    {
        foreach (Mesh mesh in Crowns.Values)
            if (mesh != null) DestroyImmediate(mesh);
        Crowns.Clear();
    }
#endif
}
