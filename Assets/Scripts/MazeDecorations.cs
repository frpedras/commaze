using System.Collections.Generic;
using UnityEngine;

/// <summary>Places editable decoration prefabs on unoccupied maze cells.</summary>
public static partial class MazeDecorations
{
    private static DecorationCatalog catalog;
#if UNITY_EDITOR
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
    private static readonly List<Prop> Prototypes = new List<Prop>();
    private static Mesh sphere, box, cylinder, taper, ring, cup, crystal, patch;
    private static Texture2D wearTexture;

    private static readonly Color Fur = new Color(.53f, .29f, .13f);
    private static readonly Color Cream = new Color(.94f, .77f, .48f);
    private static readonly Color Dark = new Color(.09f, .07f, .065f);
    private static readonly Color Brass = new Color(.78f, .49f, .16f);
    private static readonly Color Red = new Color(.66f, .12f, .085f);
    private static readonly Color Green = new Color(.17f, .40f, .16f);
    private static readonly Color Olive = new Color(.28f, .34f, .16f);
    private static readonly Color Steel = new Color(.27f, .34f, .37f);
    private static readonly Color Paper = new Color(.89f, .81f, .62f);
    private static readonly Color Violet = new Color(.49f, .20f, .88f);
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        catalog = null;
#if UNITY_EDITOR
        Materials.Clear();
        Prototypes.Clear();
        sphere = box = cylinder = taper = ring = cup = crystal = patch = null;
        wearTexture = null;
#endif
    }

    public static void Scatter(bool[,] walkable, bool[,] signs, Vector2Int start, Transform parent, int count)
    {
        if (count <= 0) return;
        var random = new System.Random();
        var cells = new List<Vector2Int>();
        int width = walkable.GetLength(0), height = walkable.GetLength(1);
        for (int x = 1; x < width - 1; x++)
        for (int y = 1; y < height - 1; y++)
        {
            if (!walkable[x, y] || signs[x, y] || Mathf.Abs(x - start.x) + Mathf.Abs(y - start.y) < 2)
                continue;
            bool nearSign = false;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (signs[x + dx, y + dy]) nearSign = true;
            if (!nearSign) cells.Add(new Vector2Int(x, y));
        }
        for (int i = cells.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            Vector2Int temp = cells[i]; cells[i] = cells[j]; cells[j] = temp;
        }

        if (catalog == null) catalog = Resources.Load<DecorationCatalog>("Decorations/DecorationCatalog");
        if (catalog == null || catalog.prefabs == null || catalog.prefabs.Length == 0)
        {
            Debug.LogWarning("Decoration catalog is missing. Generate decoration prefabs from the Tools menu.");
            return;
        }
        var root = new GameObject("Scattered decorations");
        root.transform.SetParent(parent, true);
        var types = new List<int>();
        for (int i = 0; i < catalog.prefabs.Length; i++)
            if (catalog.prefabs[i] != null) types.Add(i);
        if (types.Count == 0) return;
        for (int i = types.Count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            int temp = types[i]; types[i] = types[j]; types[j] = temp;
        }
        for (int i = 0; i < Mathf.Min(count, cells.Count); i++)
        {
            GameObject prefab = catalog.prefabs[types[i % types.Count]];
            Vector2Int cell = cells[i];
            // Tuck the prop into a random corner of its two-unit floor tile.
            float xOffset = (random.Next(2) == 0 ? -1f : 1f) * (.60f + (float)random.NextDouble() * .06f);
            float zOffset = (random.Next(2) == 0 ? -1f : 1f) * (.60f + (float)random.NextDouble() * .06f);
            Vector3 position = new Vector3(cell.x * 2f + xOffset, .008f, cell.y * 2f + zOffset);
            Object.Instantiate(prefab, position, Quaternion.Euler(0, (float)random.NextDouble() * 360f, 0), root.transform);
        }
    }

#if UNITY_EDITOR
    private static Material Paint(Color color, float shine = .25f, float emission = 0f)
    {
        string key = color.ToString("F3") + "/" + shine + "/" + emission;
        if (Materials.TryGetValue(key, out Material material)) return material;
        Material basis = Resources.Load<Material>("Decorations/DecorationBase");
        material = new Material(basis);
        material.name = "Prop " + ColorUtility.ToHtmlStringRGB(color);
        if (wearTexture == null) wearTexture = MakeWearTexture();
        material.SetTexture("_WearTex", wearTexture);
        material.color = color;
        material.SetFloat("_Glossiness", shine);
        if (emission > 0f)
        {
            material.SetColor("_EmissionColor", color * emission);
        }
        Materials.Add(key, material);
        return material;
    }

    private sealed class Prop
    {
        public string Name;
        public readonly List<Mesh> Meshes = new List<Mesh>();
        public readonly List<Material> Materials = new List<Material>();

        public void Create(Vector3 position, Quaternion rotation, Transform parent)
        {
            var go = new GameObject(Name);
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(position, rotation);
            go.transform.localScale = Vector3.one * .78f;
            for (int i = 0; i < Meshes.Count; i++)
            {
                var child = new GameObject(Materials[i].name);
                child.transform.SetParent(go.transform, false);
                child.AddComponent<MeshFilter>().sharedMesh = Meshes[i];
                child.AddComponent<MeshRenderer>().sharedMaterial = Materials[i];
            }
        }
    }

    private sealed class Model
    {
        private readonly Dictionary<Material, List<CombineInstance>> parts =
            new Dictionary<Material, List<CombineInstance>>();
        public void Add(Mesh mesh, Material material, Vector3 position, Vector3 scale, Quaternion rotation)
        {
            Add(mesh, material, Matrix4x4.TRS(position, rotation, scale));
        }
        public void Add(Mesh mesh, Material material, Matrix4x4 matrix)
        {
            if (!parts.TryGetValue(material, out var list))
                parts.Add(material, list = new List<CombineInstance>());
            list.Add(new CombineInstance { mesh = mesh, transform = matrix });
        }
        public void Part(Mesh mesh, Material material, float x, float y, float z, float sx, float sy, float sz,
            Quaternion? rotation = null)
        {
            Add(mesh, material, new Vector3(x, y, z), new Vector3(sx, sy, sz),
                rotation ?? Quaternion.identity);
        }
        public Prop Finish(string name)
        {
            var prop = new Prop { Name = name };
            foreach (var pair in parts)
            {
                var combined = new Mesh { name = name + " surfaces" };
                combined.CombineMeshes(pair.Value.ToArray(), true, true);
                WeatherGeometry(combined);
                prop.Meshes.Add(combined);
                prop.Materials.Add(pair.Key);
            }
            return prop;
        }
    }

    private static Quaternion Rot(float x, float y, float z) => Quaternion.Euler(x, y, z);

    private static float TileNoise(float x, float y, float frequencyX, float frequencyY, float seed)
    {
        float sx = x * x * (3f - 2f * x), sy = y * y * (3f - 2f * y);
        float a = Mathf.PerlinNoise(seed + x * frequencyX, seed + y * frequencyY);
        float b = Mathf.PerlinNoise(seed + (x - 1f) * frequencyX, seed + y * frequencyY);
        float c = Mathf.PerlinNoise(seed + x * frequencyX, seed + (y - 1f) * frequencyY);
        float d = Mathf.PerlinNoise(seed + (x - 1f) * frequencyX, seed + (y - 1f) * frequencyY);
        return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
    }

    private static Texture2D MakeWearTexture()
    {
        const int size = 128;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
        {
            name = "Prop surface wear", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear
        };
        var pixels = new Color[size * size];
        var random = new System.Random(411);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (float)x / size, v = (float)y / size;
            float mottle = TileNoise(u, v, 4, 4, 12) * .65f + TileNoise(u, v, 13, 13, 31) * .35f;
            float grain = (float)random.NextDouble();
            float scuff = TileNoise(u, v, 5, 65, 53);
            pixels[y * size + x] = new Color(mottle, grain, scuff, 1f);
        }
        texture.SetPixels(pixels);
        texture.Apply(true, false);
        return texture;
    }

    private static void WeatherGeometry(Mesh mesh)
    {
        Vector3[] vertices = mesh.vertices;
        for (int i = 0; i < vertices.Length; i++)
        {
            Vector3 p = vertices[i];
            // A continuous displacement keeps adjoining colored parts aligned.
            float amount = .004f * Mathf.Clamp01(p.y * 25f);
            float a = Mathf.PerlinNoise(p.x * 17f + 23f, p.z * 17f + p.y * 9f + 17f) - .5f;
            float b = Mathf.PerlinNoise(p.z * 19f + 41f, p.y * 19f + p.x * 7f + 11f) - .5f;
            float c = Mathf.PerlinNoise(p.y * 16f + 7f, p.x * 16f + p.z * 8f + 29f) - .5f;
            vertices[i] += new Vector3(a, b, c) * amount;
        }
        mesh.vertices = vertices;
        mesh.RecalculateBounds();
    }
    private static void Rod(Model m, Material mat, Vector3 a, Vector3 b, float diameter)
    {
        Vector3 delta = b - a;
        m.Add(cylinder, mat, (a + b) * .5f, new Vector3(diameter, delta.magnitude, diameter),
            Quaternion.FromToRotation(Vector3.up, delta.normalized));
    }

    private static void EnsureLibrary()
    {
        if (Prototypes.Count != 0) return;
        sphere = MakeSphere();
        box = MakeBox();
        cylinder = MakeCylinder(1f, 1f, false);
        taper = MakeCylinder(.72f, 1f, false);
        cup = MakeCylinder(1f, .82f, true);
        ring = MakeRing();
        crystal = MakeCrystal();
        patch = MakePatch();
        Material fur = Paint(Fur), cream = Paint(Cream), dark = Paint(Dark), brass = Paint(Brass, .65f);
        Material red = Paint(Red), green = Paint(Green), olive = Paint(Olive), steel = Paint(Steel, .6f);
        Material paper = Paint(Paper), violet = Paint(Violet, .55f, .35f);
        Model m = new Model();

        // Teddy bear
        m.Part(sphere, fur, 0, .28f, 0, .40f, .48f, .32f);
        m.Part(sphere, cream, 0, .29f, .14f, .24f, .30f, .07f);
        m.Part(sphere, fur, 0, .59f, 0, .39f, .36f, .33f);
        for (int s = -1; s <= 1; s += 2)
        {
            m.Part(sphere, fur, s * .16f, .74f, 0, .15f, .16f, .13f);
            m.Part(sphere, cream, s * .16f, .74f, .055f, .08f, .09f, .035f);
            m.Part(sphere, fur, s * .23f, .31f, .01f, .15f, .31f, .16f, Rot(0, 0, s * 24));
            m.Part(sphere, fur, s * .14f, .11f, .12f, .18f, .20f, .23f);
            m.Part(sphere, dark, s * .075f, .62f, .145f, .045f, .05f, .035f);
        }
        m.Part(sphere, cream, 0, .54f, .15f, .19f, .14f, .09f);
        m.Part(sphere, dark, 0, .57f, .19f, .07f, .045f, .045f);
        m.Part(box, red, 0, .43f, .16f, .18f, .045f, .055f, Rot(0, 0, 12));
        Prototypes.Add(m.Finish("Teddy bear"));
        m = new Model();

        // Flashlight lying on its side
        Quaternion along = Rot(90, 0, 0);
        m.Part(cylinder, steel, 0, .13f, -.06f, .17f, .49f, .17f, along);
        for (int i = 0; i < 4; i++)
            m.Part(cylinder, dark, 0, .13f, -.24f + i * .075f, .18f, .024f, .18f, along);
        m.Part(taper, steel, 0, .13f, .22f, .26f, .20f, .26f, along);
        m.Part(cylinder, brass, 0, .13f, .32f, .27f, .035f, .27f, along);
        m.Part(cylinder, Paint(new Color(1f, .83f, .44f), .7f, .7f), 0, .13f, .341f, .20f, .012f, .20f, along);
        m.Part(box, red, 0, .22f, .06f, .075f, .035f, .085f);
        Prototypes.Add(m.Finish("Flashlight"));
        m = new Model();

        // Backpack
        m.Part(box, olive, 0, .29f, 0, .42f, .53f, .25f);
        m.Part(box, green, 0, .47f, .03f, .43f, .18f, .26f);
        m.Part(box, olive, 0, .22f, .15f, .32f, .24f, .13f);
        for (int s = -1; s <= 1; s += 2)
        {
            m.Part(box, dark, s * .13f, .29f, .19f, .047f, .37f, .025f);
            m.Part(box, brass, s * .13f, .32f, .21f, .065f, .065f, .025f);
            m.Part(box, dark, s * .15f, .28f, -.14f, .055f, .42f, .05f);
        }
        m.Part(ring, dark, 0, .57f, 0, .21f, .13f, .21f, Rot(90, 0, 0));
        Prototypes.Add(m.Finish("Old backpack"));
        m = new Model();

        // Crystal cluster
        m.Part(box, steel, 0, .07f, 0, .46f, .14f, .40f, Rot(0, 20, 0));
        m.Part(crystal, violet, 0, .38f, 0, .25f, .64f, .25f, Rot(0, 12, -9));
        m.Part(crystal, violet, -.18f, .23f, .04f, .16f, .39f, .16f, Rot(0, 0, 24));
        m.Part(crystal, violet, .17f, .21f, .05f, .14f, .35f, .14f, Rot(0, 0, -26));
        Prototypes.Add(m.Finish("Mysterious crystal"));
        m = new Model();

        // Ceramic mug
        m.Part(cup, red, 0, .18f, 0, .29f, .32f, .29f);
        m.Part(cylinder, dark, 0, .308f, 0, .225f, .012f, .225f);
        m.Part(ring, cream, 0, .34f, 0, .37f, .32f, .37f);
        m.Part(ring, red, .20f, .19f, 0, .26f, .22f, .26f, Rot(90, 0, 0));
        Prototypes.Add(m.Finish("Coffee mug"));
        m = new Model();

        // Potted plant
        m.Part(taper, red, 0, .16f, 0, .29f, .28f, .29f, Rot(180, 0, 0));
        m.Part(cylinder, fur, 0, .30f, 0, .30f, .06f, .30f);
        m.Part(cylinder, dark, 0, .334f, 0, .24f, .018f, .24f);
        Rod(m, green, new Vector3(0, .33f, 0), new Vector3(0, .71f, 0), .025f);
        for (int i = 0; i < 6; i++)
        {
            float a = i * 60f;
            Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward;
            m.Add(sphere, green, d * .10f + Vector3.up * (.43f + i * .045f),
                new Vector3(.10f, .11f, .25f), Rot(0, a, 0) * Rot(-28, 0, 0));
        }
        Prototypes.Add(m.Finish("Potted plant"));
        m = new Model();

        // Stacked engraved coins
        for (int i = 0; i < 3; i++)
        {
            float x = i == 2 ? .14f : 0f;
            float z = i == 2 ? .10f : 0f;
            float y = .035f + i * .034f;
            m.Part(cylinder, brass, x, y, z, .27f, .035f, .27f);
            m.Part(ring, cream, x, y + .019f, z, .30f, .16f, .30f);
        }
        m.Part(box, brass, 0, .13f, 0, .055f, .025f, .12f, Rot(0, 45, 0));
        Prototypes.Add(m.Finish("Ancient coins"));
        m = new Model();

        // Closed leather book
        m.Part(box, paper, 0, .085f, 0, .33f, .105f, .46f);
        m.Part(box, red, 0, .025f, 0, .36f, .035f, .49f);
        m.Part(box, red, 0, .15f, 0, .36f, .04f, .49f);
        m.Part(box, red, -.17f, .09f, 0, .045f, .14f, .49f);
        m.Part(box, brass, 0, .173f, 0, .095f, .012f, .16f, Rot(0, 45, 0));
        for (int s = -1; s <= 1; s += 2)
            m.Part(box, brass, -.17f, .09f, s * .16f, .048f, .15f, .024f);
        Prototypes.Add(m.Finish("Closed book"));
        m = new Model();

        // Wind-up mechanical rabbit
        m.Part(sphere, brass, 0, .23f, 0, .29f, .30f, .29f);
        m.Part(sphere, steel, 0, .43f, .025f, .25f, .23f, .23f);
        for (int s = -1; s <= 1; s += 2)
        {
            m.Part(sphere, brass, s * .072f, .60f, .015f, .075f, .25f, .075f, Rot(0, 0, -s * 12));
            m.Part(sphere, dark, s * .055f, .46f, .122f, .035f, .035f, .025f);
            m.Part(sphere, steel, s * .105f, .085f, .06f, .12f, .14f, .20f);
            m.Part(sphere, brass, s * .16f, .24f, 0, .085f, .12f, .085f);
        }
        Rod(m, steel, new Vector3(0, .26f, -.10f), new Vector3(0, .26f, -.24f), .035f);
        m.Part(ring, brass, 0, .26f, -.26f, .18f, .22f, .18f, Rot(90, 0, 0));
        Prototypes.Add(m.Finish("Wind-up rabbit"));
        m = new Model();

        // Slightly deflated soccer ball with dark panels
        Vector3 ballScale = new Vector3(.43f, .24f, .43f);
        m.Add(sphere, paper, new Vector3(0, .13f, 0), ballScale, Quaternion.identity);
        for (int i = 0; i < 11; i++)
        {
            float y = 1f - 2f * (i + .5f) / 11f;
            float a = i * 2.399963f;
            Vector3 d = new Vector3(Mathf.Cos(a) * Mathf.Sqrt(1 - y * y), y,
                Mathf.Sin(a) * Mathf.Sqrt(1 - y * y));
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, d);
            m.Add(patch, dark, Matrix4x4.TRS(new Vector3(0, .13f, 0), Quaternion.identity, ballScale)
                * Matrix4x4.Rotate(rot));
        }
        Prototypes.Add(m.Finish("Flat football"));
    }

    private static Mesh Surface(string name, List<Vector3> vertices, List<int> triangles,
        List<Vector3> normals = null)
    {
        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        if (normals != null) mesh.SetNormals(normals);
        else mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static void GridQuad(List<int> triangles, int a, int b, int c, int d)
    {
        triangles.Add(a); triangles.Add(b); triangles.Add(c);
        triangles.Add(a); triangles.Add(c); triangles.Add(d);
    }

    private static Mesh MakeSphere()
    {
        const int rows = 14, columns = 24;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        for (int y = 0; y <= rows; y++)
        for (int x = 0; x <= columns; x++)
        {
            float phi = Mathf.PI * y / rows, theta = 2f * Mathf.PI * x / columns;
            Vector3 normal = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi),
                Mathf.Sin(phi) * Mathf.Sin(theta));
            v.Add(normal * .5f); n.Add(normal);
            if (y < rows && x < columns)
            {
                int a = y * (columns + 1) + x, b = a + columns + 1;
                GridQuad(t, a, a + 1, b + 1, b);
            }
        }
        return Surface("Rounded sphere", v, t, n);
    }

    private static Mesh MakeBox()
    {
        const int steps = 8;
        const float core = .38f, bevel = .12f;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
        foreach (Vector3 face in normals)
        {
            Vector3 u = Vector3.Cross(Mathf.Abs(face.y) > .5f ? Vector3.forward : Vector3.up, face).normalized;
            Vector3 w = Vector3.Cross(face, u);
            int offset = v.Count;
            for (int y = 0; y <= steps; y++)
            for (int x = 0; x <= steps; x++)
            {
                Vector3 p = face * .5f + u * ((float)x / steps - .5f) + w * ((float)y / steps - .5f);
                Vector3 nearest = new Vector3(Mathf.Clamp(p.x, -core, core), Mathf.Clamp(p.y, -core, core),
                    Mathf.Clamp(p.z, -core, core));
                Vector3 normal = (p - nearest).normalized;
                v.Add(nearest + normal * bevel); n.Add(normal);
                if (y < steps && x < steps)
                {
                    int a = offset + y * (steps + 1) + x, b = a + steps + 1;
                    GridQuad(t, a, a + 1, b + 1, b);
                }
            }
        }
        return Surface("Soft-edged box", v, t, n);
    }

    private static Mesh MakeCylinder(float top, float bottom, bool hollow)
    {
        const int sides = 24;
        var profile = new List<Vector2> { new Vector2(0, -.5f), new Vector2(bottom * .5f, -.5f),
            new Vector2(top * .5f, .5f) };
        if (hollow)
        {
            profile.Add(new Vector2(top * .39f, .5f));
            profile.Add(new Vector2(bottom * .35f, -.38f));
            profile.Add(new Vector2(0, -.38f));
        }
        else profile.Add(new Vector2(0, .5f));
        var v = new List<Vector3>(); var t = new List<int>();
        for (int row = 0; row < profile.Count - 1; row++)
        {
            int offset = v.Count;
            for (int j = 0; j < 2; j++)
            for (int i = 0; i <= sides; i++)
            {
                Vector2 p = profile[row + j];
                float a = i * Mathf.PI * 2f / sides;
                v.Add(new Vector3(p.x * Mathf.Cos(a), p.y, p.x * Mathf.Sin(a)));
                if (j == 0 && i < sides)
                {
                    int first = offset + i, next = first + sides + 1;
                    GridQuad(t, first, next, next + 1, first + 1);
                }
            }
        }
        return Surface(hollow ? "Hollow cup" : "Turned cylinder", v, t);
    }

    private static Mesh MakeRing()
    {
        const int around = 28, tube = 8;
        var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i <= around; i++)
        for (int j = 0; j <= tube; j++)
        {
            float a = i * Mathf.PI * 2f / around, b = j * Mathf.PI * 2f / tube;
            Vector3 radial = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            Vector3 normal = radial * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
            v.Add(radial * .38f + normal * .065f); n.Add(normal);
            if (i < around && j < tube)
            {
                int p = i * (tube + 1) + j, next = p + tube + 1;
                GridQuad(t, p, p + 1, next + 1, next);
            }
        }
        return Surface("Rounded ring", v, t, n);
    }

    private static Mesh MakeCrystal()
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI / 3f, b = (i + 1) * Mathf.PI / 3f;
            Vector3 lowA = new Vector3(Mathf.Cos(a) * .34f, -.5f, Mathf.Sin(a) * .34f);
            Vector3 lowB = new Vector3(Mathf.Cos(b) * .34f, -.5f, Mathf.Sin(b) * .34f);
            Vector3 highA = new Vector3(Mathf.Cos(a) * .5f, .17f, Mathf.Sin(a) * .5f);
            Vector3 highB = new Vector3(Mathf.Cos(b) * .5f, .17f, Mathf.Sin(b) * .5f);
            int p = v.Count;
            v.Add(lowA); v.Add(highA); v.Add(highB); v.Add(lowB);
            GridQuad(t, p, p + 1, p + 2, p + 3);
            p = v.Count;
            v.Add(highA); v.Add(new Vector3(0, .5f, 0)); v.Add(highB);
            t.Add(p); t.Add(p + 1); t.Add(p + 2);
        }
        return Surface("Crystal facets", v, t);
    }

    private static Mesh MakePatch()
    {
        const int edgeSteps = 4, rings = 4, perimeter = 5 * edgeSteps;
        var v = new List<Vector3> { Vector3.up * .507f }; var n = new List<Vector3> { Vector3.up };
        var t = new List<int>();
        for (int r = 1; r <= rings; r++)
        for (int i = 0; i < perimeter; i++)
        {
            int edge = i / edgeSteps;
            float a = edge * Mathf.PI * 2f / 5f, b = (edge + 1) * Mathf.PI * 2f / 5f;
            Vector2 point = Vector2.Lerp(new Vector2(Mathf.Cos(a), Mathf.Sin(a)),
                new Vector2(Mathf.Cos(b), Mathf.Sin(b)), (float)(i % edgeSteps) / edgeSteps) * (.19f * r / rings);
            Vector3 normal = new Vector3(point.x, Mathf.Sqrt(.507f * .507f - point.sqrMagnitude), point.y).normalized;
            v.Add(normal * .507f); n.Add(normal);
            int current = 1 + (r - 1) * perimeter + i;
            int next = 1 + (r - 1) * perimeter + (i + 1) % perimeter;
            if (r == 1) { t.Add(0); t.Add(next); t.Add(current); }
            else GridQuad(t, current - perimeter, next - perimeter, next, current);
        }
        return Surface("Football panel", v, t, n);
    }
#endif
}
