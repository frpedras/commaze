using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Carved sandstone reliefs on the exposed faces of the pyramid corridors.</summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class PyramidWall : MonoBehaviour
{
    [SerializeField] private Material trim, cut, turquoise, gold;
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
        int variant = (Mathf.RoundToInt(transform.position.x / 2f) * 3 +
            Mathf.RoundToInt(transform.position.z / 2f) * 5) & 3;
        int key = (mask & 15) | (variant << 4);
        if (!Cache.TryGetValue(key, out Mesh[] meshes) || meshes == null)
            Cache[key] = meshes = Build(mask, variant, GetComponent<MeshFilter>().sharedMesh);
        Material[] materials = { trim, cut, turquoise, gold };
        for (int i = 0; i < meshes.Length; i++)
        {
            if (meshes[i] == null || materials[i] == null) continue;
            var go = new GameObject("Carved relief " + i);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = meshes[i];
            go.AddComponent<MeshRenderer>().sharedMaterial = materials[i];
        }
    }

    private static Mesh[] Build(int mask, int variant, Mesh cube)
    {
        var parts = new List<CombineInstance>[4];
        for (int i = 0; i < 4; i++) parts[i] = new List<CombineInstance>();
        for (int side = 0; side < 4; side++)
        {
            if ((mask & (1 << side)) != 0) continue;
            Vector3 n = Directions[side];
            Quaternion face = Quaternion.LookRotation(n, Vector3.up);
            Vector3 right = face * Vector3.right;
            void Box(int group, float x, float y, float depth, float w, float h, float d, float angle = 0)
            {
                Vector3 pos = n * depth + right * x + Vector3.up * y;
                parts[group].Add(new CombineInstance { mesh = cube, transform = Matrix4x4.TRS(pos,
                    face * Quaternion.Euler(0, 0, angle), new Vector3(w, h, d)) });
            }
            void Stroke(int group, Vector2 a, Vector2 b, float width, float depth)
            {
                Vector2 delta = b - a, mid = (a + b) * .5f;
                Box(group, mid.x, mid.y, depth, delta.magnitude, width, .012f,
                    Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
            Vector2 Point(float x, float y) => new Vector2(x * .30f, .035f + y * .19f);
            void Line(Vector2 a, Vector2 b)
            {
                Stroke(1, a, b, .025f, .515f);
                Stroke(3, a, b, .009f, .525f);
            }
            void Path(params Vector2[] points)
            {
                for (int i = 1; i < points.Length; i++) Line(points[i - 1], points[i]);
            }
            void Ring(float x, float y, float rx, float ry, int count = 20)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = i * Mathf.PI * 2 / count, b = (i + 1) * Mathf.PI * 2 / count;
                    Line(Point(x + Mathf.Cos(a) * rx, y + Mathf.Sin(a) * ry),
                         Point(x + Mathf.Cos(b) * rx, y + Mathf.Sin(b) * ry));
                }
            }
            // Heavy courses, painted friezes and narrow pilasters.
            Box(0, 0, -.435f, .52f, 1, .085f, .06f);
            Box(0, 0, -.34f, .515f, 1, .035f, .04f);
            Box(0, 0, .35f, .515f, 1, .045f, .045f);
            Box(0, 0, .445f, .525f, 1, .07f, .065f);
            Box(2, 0, .395f, .525f, .98f, .018f, .04f);
            Box(3, 0, -.375f, .53f, .98f, .009f, .035f);
            foreach (float x in new[] { -.46f, .46f })
            {
                Box(0, x, 0, .52f, .065f, .68f, .045f);
                Box(1, x, 0, .546f, .012f, .59f, .012f);
            }
            // Relief motifs alternate between the sun, lotus, ankh and eye.
            switch ((variant + side) & 3)
            {
                case 0:
                    Ring(0, .12f, .42f, .42f);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI / 6;
                        Line(Point(Mathf.Cos(a) * .52f, .12f + Mathf.Sin(a) * .52f),
                             Point(Mathf.Cos(a) * .83f, .12f + Mathf.Sin(a) * .83f));
                    }
                    break;
                case 1:
                    Path(Point(0,-.8f), Point(0,.35f), Point(-.23f,.72f), Point(0,.94f),
                        Point(.23f,.72f), Point(0,.35f));
                    Path(Point(0,-.2f), Point(-.58f,.08f), Point(-.83f,.65f), Point(-.30f,.39f), Point(0,-.2f));
                    Path(Point(0,-.2f), Point(.58f,.08f), Point(.83f,.65f), Point(.30f,.39f), Point(0,-.2f));
                    break;
                case 2:
                    Ring(0,.48f,.36f,.42f);
                    Path(Point(0,.06f), Point(0,-.85f));
                    Path(Point(-.65f,-.15f), Point(.65f,-.15f));
                    break;
                default:
                    Path(Point(-.9f,.12f), Point(-.48f,.52f), Point(0,.64f), Point(.5f,.5f), Point(.9f,.12f),
                        Point(.45f,-.16f), Point(0,-.25f), Point(-.5f,-.12f), Point(-.9f,.12f));
                    Ring(0,.18f,.22f,.33f, 14);
                    Path(Point(.15f,-.22f), Point(.42f,-.75f), Point(.73f,-.64f));
                    break;
            }
        }
        var result = new Mesh[4];
        for (int i = 0; i < result.Length; i++)
        {
            if (parts[i].Count == 0) continue;
            var mesh = new Mesh { name = "Pyramid relief", hideFlags = HideFlags.HideAndDontSave };
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.CombineMeshes(parts[i].ToArray(), true, true);
            result[i] = mesh;
        }
        return result;
    }
}
