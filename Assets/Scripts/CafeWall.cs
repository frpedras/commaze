using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Paneled café walls with rain-streaked windows and chalkboards.</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class CafeWall : MonoBehaviour
{
    [SerializeField] private Material wood, brass, glass, board, chalk;
    private static readonly Dictionary<int, Mesh[]> Cache = new Dictionary<int, Mesh[]>();
    private static readonly Vector3[] Directions = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
    private bool configured;

    private void Awake()
    {
        transform.position += Vector3.up * .75f;
        Vector3 scale = transform.localScale;
        scale.y = 4.5f;
        transform.localScale = scale;
    }

    private void Start() { if (!configured) SetNeighbors(0); }

    public void SetNeighbors(int mask)
    {
        if (configured) return;
        configured = true;
        int x = Mathf.RoundToInt(transform.position.x / 2f);
        int z = Mathf.RoundToInt(transform.position.z / 2f);
        int variant = (x * 3 + z * 5) & 3;
        int key = (mask & 15) | (variant << 4);
        if (!Cache.TryGetValue(key, out Mesh[] meshes) || meshes == null)
            Cache[key] = meshes = Build(mask, variant, GetComponent<MeshFilter>().sharedMesh);
        Material[] materials = { wood, brass, glass, board, chalk };
        for (int i = 0; i < meshes.Length; i++)
        {
            if (meshes[i] == null || materials[i] == null) continue;
            var go = new GameObject("Café detail " + i);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[i];
            go.AddComponent<MeshRenderer>().sharedMaterial = materials[i];
        }
    }

    private static Mesh[] Build(int mask, int variant, Mesh cube)
    {
        var parts = new List<CombineInstance>[5];
        for (int i = 0; i < parts.Length; i++) parts[i] = new List<CombineInstance>();
        for (int side = 0; side < 4; side++)
        {
            if ((mask & (1 << side)) != 0) continue;
            Vector3 n = Directions[side];
            Quaternion rotation = Quaternion.LookRotation(n, Vector3.up);
            Vector3 right = rotation * Vector3.right;
            void Box(int group, float u, float y, float depth, float w, float h, float d)
            {
                parts[group].Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(
                    n * depth + right * u + Vector3.up * y, rotation, new Vector3(w, h, d)) });
            }
            // Raised walnut wainscoting and its brass rail.
            Box(0, 0, -.34f, .505f, 1, .30f, .024f);
            Box(0, 0, -.19f, .52f, 1, .045f, .05f);
            Box(1, 0, -.168f, .546f, .98f, .009f, .016f);
            for (int panel = 0; panel < 3; panel++)
            {
                float u = (panel - 1) * .32f;
                Box(0, u, -.34f, .527f, .275f, .22f, .025f);
                Box(1, u, -.435f, .544f, .24f, .006f, .01f);
            }
            Box(0, 0, .45f, .51f, 1, .055f, .045f);
            if (((variant + side) & 3) == 0)
            {
                // A framed menu board with chalk lines and a small cup emblem.
                Box(0, 0, .13f, .52f, .82f, .52f, .04f);
                Box(3, 0, .13f, .546f, .72f, .45f, .025f);
                Box(1, 0, .34f, .564f, .68f, .008f, .012f);
                for (int line = 0; line < 4; line++)
                {
                    float y = .23f - line * .078f;
                    Box(4, -.08f, y, .565f, .37f - line * .035f, .008f, .012f);
                    Box(4, .25f, y, .565f, .06f, .008f, .012f);
                }
            }
            else
            {
                // Deep sill, divided panes and a narrow gilded frame.
                Box(2, 0, .13f, .52f, .76f, .49f, .025f);
                Box(0, -.405f, .13f, .54f, .065f, .56f, .07f);
                Box(0, .405f, .13f, .54f, .065f, .56f, .07f);
                Box(0, 0, .385f, .54f, .86f, .045f, .065f);
                Box(0, 0, -.135f, .55f, .91f, .055f, .10f);
                Box(0, 0, .13f, .545f, .035f, .49f, .045f);
                Box(0, 0, .20f, .545f, .76f, .018f, .045f);
                Box(1, 0, -.115f, .602f, .86f, .008f, .013f);
            }
        }
        var result = new Mesh[5];
        for (int i = 0; i < result.Length; i++)
        {
            if (parts[i].Count == 0) continue;
            var mesh = new Mesh { name = "Café wall details", hideFlags = HideFlags.HideAndDontSave };
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.CombineMeshes(parts[i].ToArray(), true, true);
            result[i] = mesh;
        }
        return result;
    }
}
