using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws the sun, rays and motes, or a light sweep over the panel.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class WinnerOrnaments : MaskableGraphic
{
    public enum Layer { Backdrop, PanelShimmer }

    [SerializeField] private Layer layer;
    [SerializeField] private bool forestMotif;
    [SerializeField] private bool libraryMotif;
    [SerializeField] private bool cafeMotif;
    [SerializeField] private bool retroMotif;
    [SerializeField] private Color gold = new Color(1f, 0.73f, 0.30f);
    [SerializeField, Range(0f, 1f)] private float rayStrength = 0.20f;
    [SerializeField, Range(0f, 1f)] private float shimmerStrength = 0.24f;

    private float started;

    protected override void OnEnable()
    {
        base.OnEnable();
        raycastTarget = false;
        started = Time.unscaledTime;
    }

    private void Update()
    {
        if (Application.isPlaying)
            SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!Application.isPlaying)
            return;
        Rect r = rectTransform.rect;
        float time = Time.unscaledTime - started;
        if (layer == Layer.PanelShimmer)
        {
            DrawShimmer(mesh, r, time);
            return;
        }

        float unit = Mathf.Min(r.width, r.height);
        Vector2 sun = new Vector2(r.xMin + r.width * 0.5f, r.yMin + r.height * 0.83f);
        DrawRays(mesh, sun, unit * 1.15f, time);
        DrawMotes(mesh, r, unit, time);
        if (retroMotif)
            DrawSmiley(mesh, sun, unit * .045f);
        else if (cafeMotif)
            DrawCupEmblem(mesh, sun, unit * 0.045f, time);
        else if (libraryMotif)
            DrawBookEmblem(mesh, sun, unit * 0.045f, time);
        else if (forestMotif)
            DrawLeafEmblem(mesh, sun, unit * 0.045f, time);
        else
            DrawEmblem(mesh, sun, unit * 0.045f, time);
    }

    private void DrawRays(VertexHelper mesh, Vector2 center, float radius, float time)
    {
        Color inner = gold;
        inner.a *= rayStrength;
        Color outer = gold;
        outer.a = 0f;
        for (int i = 0; i < 32; i++)
        {
            float angle = i * Mathf.PI * 2f / 32f + time * 0.035f;
            Vector2 a = Direction(angle - 0.025f) * radius + center;
            Vector2 b = Direction(angle + 0.025f) * radius + center;
            Triangle(mesh, center, a, b, inner, outer, outer);
        }
    }

    private void DrawMotes(VertexHelper mesh, Rect r, float unit, float time)
    {
        for (int i = 0; i < 65; i++)
        {
            float seed = Fraction(Mathf.Sin(i * 127.1f + 19.7f) * 43758.5f);
            float x = Fraction(Mathf.Sin(i * 91.7f + 3.1f) * 21341.3f);
            float y = Mathf.Repeat(seed + time * (0.025f + seed * 0.025f), 1f);
            Vector2 p = new Vector2(r.xMin + r.width * x + Mathf.Sin(time + i) * unit * 0.018f,
                r.yMin + r.height * y);
            Color c = gold;
            c.a *= Mathf.Sin(y * Mathf.PI) * (0.35f + 0.22f * Mathf.Sin(time * 2f + i));
            float size = unit * (0.0015f + seed * 0.0025f);
            Diamond(mesh, p, size, c);
        }
    }

    private void DrawEmblem(VertexHelper mesh, Vector2 center, float radius, float time)
    {
        Color bright = Color.Lerp(gold, Color.white, 0.35f);
        bright.a = 0.9f + 0.1f * Mathf.Sin(time * 2f);
        Color edge = gold;
        edge.a = 0.8f;
        for (int i = 0; i < 24; i++)
        {
            float angle = i * Mathf.PI * 2f / 24f;
            Vector2 a = center + Direction(angle - 0.055f) * radius * 0.88f;
            Vector2 b = center + Direction(angle + 0.055f) * radius * 0.88f;
            Vector2 tip = center + Direction(angle) * radius * (i % 2 == 0 ? 1.35f : 1.15f);
            Triangle(mesh, a, b, tip, edge, edge, bright);
            Vector2 innerA = center + Direction(angle) * radius * 0.63f;
            Vector2 innerB = center + Direction(angle + Mathf.PI * 2f / 24f) * radius * 0.63f;
            Vector2 outerA = center + Direction(angle) * radius * 0.76f;
            Vector2 outerB = center + Direction(angle + Mathf.PI * 2f / 24f) * radius * 0.76f;
            Quad(mesh, innerA, outerA, outerB, innerB, edge, edge, edge, edge);
            Triangle(mesh, center, innerA, innerB, bright, edge, edge);
        }
        Diamond(mesh, center, radius * 0.29f, Color.white);
        for (int side = -1; side <= 1; side += 2)
        for (int feather = 0; feather < 4; feather++)
        {
            float y = radius * (0.34f - feather * 0.23f);
            float length = radius * (3.4f - feather * 0.48f);
            Vector2 a = center + new Vector2(side * radius * 0.95f, y);
            Vector2 b = center + new Vector2(side * length, y + radius * 0.30f);
            Vector2 c = b + Vector2.down * radius * 0.13f;
            Vector2 d = a + Vector2.down * radius * 0.15f;
            Quad(mesh, a, b, c, d, edge, bright, edge, edge);
        }
    }

    private void DrawLeafEmblem(VertexHelper mesh, Vector2 center, float radius, float time)
    {
        Color edge = gold;
        edge.a = 0.85f;
        Color light = Color.Lerp(gold, Color.white, 0.45f);
        light.a = 0.9f + 0.1f * Mathf.Sin(time * 2f);
        Vector2 bottom = center + Vector2.down * radius;
        Vector2 tip = center + Vector2.up * radius * 1.2f;
        Vector2 left = center + Vector2.left * radius * 0.62f;
        Vector2 right = center + Vector2.right * radius * 0.62f;
        Triangle(mesh, bottom, left, tip, edge, edge, light);
        Triangle(mesh, bottom, tip, right, edge, light, light);
        for (int side = -1; side <= 1; side += 2)
        for (int i = 0; i < 4; i++)
        {
            Vector2 root = center + new Vector2(side * radius * (0.65f + i * 0.56f), radius * (-0.65f + i * 0.19f));
            Vector2 end = root + new Vector2(side * radius * 0.75f, radius * 0.72f);
            Vector2 middle = (root + end) * 0.5f;
            Vector2 spread = new Vector2(-side * radius * 0.16f, radius * 0.17f);
            Triangle(mesh, root, middle + spread, end, edge, edge, light);
            Triangle(mesh, root, end, middle - spread, edge, light, light);
        }
    }

    private void DrawBookEmblem(VertexHelper mesh, Vector2 center, float radius, float time)
    {
        Color edge = gold;
        edge.a = 0.9f;
        Color page = Color.Lerp(gold, Color.white, 0.45f);
        page.a = 0.9f + 0.1f * Mathf.Sin(time * 2f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 fold = center + Vector2.down * radius * 0.8f;
            Vector2 top = center + Vector2.up * radius * 0.55f;
            Vector2 outerTop = center + new Vector2(side * radius * 1.5f, radius);
            Vector2 outerBottom = center + new Vector2(side * radius * 1.5f, -radius * 0.3f);
            Quad(mesh, fold, outerBottom, outerTop, top, edge, edge, page, page);
            for (int line = 0; line < 3; line++)
            {
                float y = radius * (-0.18f + line * 0.23f);
                Vector2 a = center + new Vector2(side * radius * 0.22f, y);
                Vector2 b = center + new Vector2(side * radius * 1.28f, y + radius * 0.25f);
                Quad(mesh, a, b, b + Vector2.up * radius * 0.035f,
                    a + Vector2.up * radius * 0.035f, edge, edge, edge, edge);
            }
        }
        Diamond(mesh, center + Vector2.up * radius * 1.65f, radius * 0.18f, page);
    }

    private void DrawCupEmblem(VertexHelper mesh, Vector2 center, float r, float time)
    {
        Color edge = gold;
        edge.a = .9f;
        Color light = Color.Lerp(gold, Color.white, .4f);
        light.a = .9f + .1f * Mathf.Sin(time * 2f);
        Vector2 top = center + Vector2.up * r * .35f;
        Quad(mesh, top + Vector2.left * r, top + Vector2.right * r,
            center + new Vector2(.72f * r, -.65f * r), center + new Vector2(-.72f * r, -.65f * r),
            light, light, edge, edge);
        Quad(mesh, center + new Vector2(-1.25f * r, -.77f * r), center + new Vector2(1.3f * r, -.77f * r),
            center + new Vector2(.95f * r, -.91f * r), center + new Vector2(-.95f * r, -.91f * r),
            edge, edge, light, light);
        for (int i = 0; i < 12; i++)
        {
            float a = -Mathf.PI / 2 + i * Mathf.PI / 12;
            float b = a + Mathf.PI / 12;
            Vector2 origin = center + new Vector2(.88f * r, -.13f * r);
            Quad(mesh, origin + Direction(a) * r * .48f, origin + Direction(b) * r * .48f,
                origin + Direction(b) * r * .32f, origin + Direction(a) * r * .32f, edge, edge, light, light);
        }
        for (int i = -1; i <= 1; i++)
        for (int j = 0; j < 5; j++)
        {
            float y = .55f + j * .19f;
            Vector2 p = center + new Vector2((i * .43f + .10f * Mathf.Sin(j * .9f + time * 2)) * r, y * r);
            Diamond(mesh, p, r * .045f * (1 - j * .12f), light);
        }
    }

    private void DrawSmiley(VertexHelper mesh, Vector2 center, float r)
    {
        Color face = new Color(1f, .84f, .16f, 1f);
        Color ink = new Color(.10f, .10f, .08f, 1f);
        for (int i = 0; i < 32; i++)
        {
            float a = i * Mathf.PI * 2 / 32, b = (i + 1) * Mathf.PI * 2 / 32;
            Triangle(mesh, center, center + Direction(a) * r, center + Direction(b) * r, face, face, face);
        }
        Diamond(mesh, center + new Vector2(-.34f, .28f) * r, r * .13f, ink);
        Diamond(mesh, center + new Vector2(.34f, .28f) * r, r * .13f, ink);
        for (int i = 0; i < 12; i++)
        {
            float a = Mathf.PI * (1.12f + i * .76f / 12), b = a + Mathf.PI * .76f / 12;
            Quad(mesh, center + Direction(a) * r * .54f, center + Direction(b) * r * .54f,
                center + Direction(b) * r * .43f, center + Direction(a) * r * .43f, ink, ink, ink, ink);
        }
    }

    private void DrawShimmer(VertexHelper mesh, Rect r, float time)
    {
        if (time > 2.2f)
            return;
        float sweep = Mathf.Lerp(-0.3f, 1.3f, Mathf.Clamp01((time - 0.35f) / 1.7f));
        const int columns = 48;
        const int rows = 8;
        for (int y = 0; y < rows; y++)
        for (int x = 0; x < columns; x++)
        {
            int index = mesh.currentVertCount;
            AddShimmerVertex(mesh, r, (float)x / columns, (float)y / rows, sweep);
            AddShimmerVertex(mesh, r, (float)(x + 1) / columns, (float)y / rows, sweep);
            AddShimmerVertex(mesh, r, (float)(x + 1) / columns, (float)(y + 1) / rows, sweep);
            AddShimmerVertex(mesh, r, (float)x / columns, (float)(y + 1) / rows, sweep);
            mesh.AddTriangle(index, index + 1, index + 2);
            mesh.AddTriangle(index, index + 2, index + 3);
        }
    }

    private void AddShimmerVertex(VertexHelper mesh, Rect r, float x, float y, float sweep)
    {
        Color c = Color.Lerp(gold, Color.white, 0.8f);
        float band = Mathf.Clamp01(1f - Mathf.Abs(x + (y - 0.5f) * 0.18f - sweep) / 0.09f);
        c.a *= shimmerStrength * band * band;
        mesh.AddVert(new Vector2(r.xMin + x * r.width, r.yMin + y * r.height), c, Vector2.zero);
    }

    private static float Fraction(float value) => value - Mathf.Floor(value);
    private static Vector2 Direction(float angle) => new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

    private static void Diamond(VertexHelper mesh, Vector2 p, float size, Color c)
    {
        Quad(mesh, p + Vector2.up * size * 1.6f, p + Vector2.right * size,
            p + Vector2.down * size * 1.6f, p + Vector2.left * size, c, c, c, c);
    }

    private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
    {
        int i = mesh.currentVertCount;
        mesh.AddVert(a, ca, Vector2.zero);
        mesh.AddVert(b, cb, Vector2.zero);
        mesh.AddVert(c, cc, Vector2.zero);
        mesh.AddTriangle(i, i + 1, i + 2);
    }

    private static void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d,
        Color ca, Color cb, Color cc, Color cd)
    {
        int i = mesh.currentVertCount;
        mesh.AddVert(a, ca, Vector2.zero);
        mesh.AddVert(b, cb, Vector2.zero);
        mesh.AddVert(c, cc, Vector2.zero);
        mesh.AddVert(d, cd, Vector2.zero);
        mesh.AddTriangle(i, i + 1, i + 2);
        mesh.AddTriangle(i, i + 2, i + 3);
    }
}
