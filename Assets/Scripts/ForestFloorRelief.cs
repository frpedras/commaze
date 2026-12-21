using UnityEngine;

/// <summary>Shallow, seamless relief sampled from the Forest floor's height map.</summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class ForestFloorRelief : MonoBehaviour
{
    private const int Steps = 48;
    private const float Relief = .15f;
    private const float WorldSize = 4f;
    private static readonly Mesh[,] Meshes = new Mesh[2, 2];
    private MeshFilter filter;
    private Mesh original;
    private Texture2D heightMap;
    private Vector2Int tile;

    private void OnEnable()
    {
        if (!gameObject.scene.IsValid()) return;
        filter = GetComponent<MeshFilter>();
        original = filter.sharedMesh;
        Material material = GetComponent<MeshRenderer>().sharedMaterial;
        if (material == null || !material.HasProperty("_StoneMap")) return;
        heightMap = material.GetTexture("_StoneMap") as Texture2D;
        if (heightMap == null || !heightMap.isReadable) return;
        Apply();
    }

    private void Update()
    {
        if (!Application.isPlaying && filter != null && heightMap != null && heightMap.isReadable
            && TileAt(transform.position) != tile) Apply();
    }

    private void OnDisable()
    {
        if (filter != null) filter.sharedMesh = original;
        filter = null;
        heightMap = null;
    }

    private static int Mod(int value, int modulus) => (value % modulus + modulus) % modulus;

    private static Vector2Int TileAt(Vector3 position)
    {
        return new Vector2Int(Mod(Mathf.RoundToInt(position.x / 2f), 2),
            Mod(Mathf.RoundToInt(position.z / 2f), 2));
    }

    private void Apply()
    {
        tile = TileAt(transform.position);
        if (Meshes[tile.x, tile.y] == null)
            Meshes[tile.x, tile.y] = BuildMesh(tile.x, tile.y, heightMap);
        filter.sharedMesh = Meshes[tile.x, tile.y];
    }

    private static float Height(Texture2D map, float x, float z)
    {
        float alpha = map.GetPixelBilinear(x / WorldSize, z / WorldSize).a;
        return Mathf.Max(0f, alpha - .24f) * Relief;
    }

    private static Mesh BuildMesh(int tx, int tz, Texture2D map)
    {
        int stride = Steps + 1;
        var vertices = new Vector3[stride * stride];
        var normals = new Vector3[vertices.Length];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[Steps * Steps * 6];
        const float epsilon = .0125f;
        for (int z = 0; z <= Steps; z++)
        for (int x = 0; x <= Steps; x++)
        {
            int i = z * stride + x;
            float u = (float)x / Steps, v = (float)z / Steps;
            float wx = (tx + u - .5f) * 2f, wz = (tz + v - .5f) * 2f;
            vertices[i] = new Vector3((u - .5f) * 10f, Height(map, wx, wz), (v - .5f) * 10f);
            float dx = (Height(map, wx + epsilon, wz) - Height(map, wx - epsilon, wz)) / (2f * epsilon);
            float dz = (Height(map, wx, wz + epsilon) - Height(map, wx, wz - epsilon)) / (2f * epsilon);
            // The plane prefab scales its horizontal axes by 0.2.
            normals[i] = new Vector3(-dx * .2f, 1f, -dz * .2f).normalized;
            uv[i] = new Vector2(u, v);
            if (x == Steps || z == Steps) continue;
            int t = (z * Steps + x) * 6;
            triangles[t] = i; triangles[t + 1] = i + stride; triangles[t + 2] = i + stride + 1;
            triangles[t + 3] = i; triangles[t + 4] = i + stride + 1; triangles[t + 5] = i + 1;
        }
        var mesh = new Mesh { name = "Forest leaf litter relief", hideFlags = HideFlags.HideAndDontSave };
        mesh.vertices = vertices;
        mesh.normals = normals;
        mesh.uv = uv;
        mesh.triangles = triangles;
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
        for (int x = 0; x < 2; x++)
        for (int z = 0; z < 2; z++)
        {
            if (Meshes[x, z] != null) DestroyImmediate(Meshes[x, z]);
            Meshes[x, z] = null;
        }
    }
#endif
}
