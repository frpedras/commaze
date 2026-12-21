using UnityEngine;
using UnityEngine.UI;

/// <summary>Draws looping, screen-space fireworks behind the winner panel.</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class WinnerFireworks : MaskableGraphic
{
    [SerializeField, Range(0.5f, 1.5f)] private float burstSize = 1f;
    [SerializeField, Range(12, 80)] private int sparksPerBurst = 46;
    [SerializeField, Range(0.05f, 0.5f)] private float trailLength = 0.30f;
    [SerializeField, Range(0.3f, 1.2f)] private float launchDuration = 0.7f;
    [SerializeField] private Color gold = new Color(1f, 0.73f, 0.28f);
    [SerializeField] private Color coral = new Color(1f, 0.34f, 0.22f);
    [SerializeField] private Color turquoise = new Color(0.27f, 0.87f, 0.82f);

    private static readonly Vector2[] Positions =
    {
        new Vector2(0.13f, 0.73f), new Vector2(0.87f, 0.70f),
        new Vector2(0.10f, 0.28f), new Vector2(0.90f, 0.25f),
        new Vector2(0.50f, 0.91f)
    };

    private struct Spark
    {
        public Vector2 Direction;
        public float Speed;
        public float Twinkle;
    }

    private Spark[,] sparks;
    private float started;
    private const float Lifetime = 1.65f;
    private const float Cycle = 3.3f;

    protected override void OnEnable()
    {
        base.OnEnable();
        raycastTarget = false;
        started = Time.unscaledTime;
        if (Application.isPlaying)
            BuildSparks();
    }

    private void BuildSparks()
    {
        sparksPerBurst = Mathf.Clamp(sparksPerBurst, 12, 80);
        sparks = new Spark[Positions.Length, sparksPerBurst];
        var random = new System.Random(8147);
        for (int burst = 0; burst < Positions.Length; burst++)
        for (int i = 0; i < sparksPerBurst; i++)
        {
            float angle = (i + (float)random.NextDouble() * 0.55f) * Mathf.PI * 2f / sparksPerBurst;
            sparks[burst, i] = new Spark
            {
                Direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)),
                Speed = 0.68f + (float)random.NextDouble() * 0.42f,
                Twinkle = (float)random.NextDouble() * Mathf.PI * 2f
            };
        }
    }

    private void Update()
    {
        if (Application.isPlaying)
            SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (!Application.isPlaying || sparks == null)
            return;

        Rect bounds = rectTransform.rect;
        float radius = Mathf.Min(bounds.width, bounds.height) * 0.19f * burstSize;
        float elapsed = Time.unscaledTime - started;
        for (int burst = 0; burst < Positions.Length; burst++)
        {
            float age = elapsed - burst * 0.34f;
            if (age < 0f)
                continue;
            int cycle = Mathf.FloorToInt(age / Cycle);
            Vector2 center = new Vector2(bounds.xMin + bounds.width * Positions[burst].x,
                bounds.yMin + bounds.height * Positions[burst].y);
            Color tint = (burst + cycle) % 3 == 0 ? gold : (burst + cycle) % 3 == 1 ? coral : turquoise;
            float phase = age - cycle * Cycle;
            float launchTime = Mathf.Max(0.01f, launchDuration);
            if (phase < launchTime + 0.16f)
            {
                float progress = Mathf.Clamp01(phase / launchTime);
                float remainingGlow = 1f - Mathf.Clamp01((phase - launchTime) / 0.16f);
                AddLaunchTrail(mesh, bounds, center, burst, progress, radius, tint, remainingGlow);
            }

            float t = (phase - launchTime) / Lifetime;
            if (t < 0f || t >= 1f)
                continue;

            float rotation = cycle * 0.47f;
            float cos = Mathf.Cos(rotation);
            float sin = Mathf.Sin(rotation);
            float fade = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 1f, t));

            for (int i = 0; i < sparks.GetLength(1); i++)
            {
                Spark spark = sparks[burst, i];
                Vector2 direction = new Vector2(spark.Direction.x * cos - spark.Direction.y * sin,
                    spark.Direction.x * sin + spark.Direction.y * cos);
                Vector2 head = Position(center, direction, radius * spark.Speed, t);
                float flicker = 0.76f + 0.24f * Mathf.Sin(t * 34f + spark.Twinkle);
                Color bright = tint;
                bright.a *= fade * flicker;
                float width = radius * 0.008f * (0.65f + fade * 0.35f);
                AddSparkTrail(mesh, center, direction, radius * spark.Speed, t, width, bright);
                Color hot = Color.Lerp(bright, Color.white, 0.35f);
                hot.a = bright.a;
                AddDiamond(mesh, head, width * 1.45f, hot);
            }

            if (t < 0.16f)
            {
                Color flash = Color.Lerp(tint, Color.white, 0.7f);
                flash.a *= 1f - t / 0.16f;
                AddDiamond(mesh, center, radius * 0.055f * (1f - t / 0.16f), flash);
            }
        }
    }

    private static Vector2 Position(Vector2 center, Vector2 direction, float radius, float t)
    {
        float spread = (1f - Mathf.Exp(-2.6f * t)) / (1f - Mathf.Exp(-2.6f));
        return center + direction * radius * spread + Vector2.down * (radius * 0.30f * t * t);
    }

    private static Vector2 LaunchPosition(Rect bounds, Vector2 center, int burst, float t)
    {
        float rise = 1f - Mathf.Pow(1f - t, 1.35f);
        float bend = (burst % 2 == 0 ? 1f : -1f) * bounds.width * 0.035f;
        Vector2 start = new Vector2(center.x - bend, bounds.yMin - bounds.height * 0.03f);
        return Vector2.Lerp(start, center, rise) + Vector2.right * (Mathf.Sin(t * Mathf.PI) * bend);
    }

    private static void AddLaunchTrail(VertexHelper mesh, Rect bounds, Vector2 center, int burst,
        float progress, float radius, Color tint, float opacity)
    {
        const int segments = 10;
        float tail = Mathf.Max(0f, progress - 0.38f);
        Vector2 start = LaunchPosition(bounds, center, burst, tail);
        Color hot = Color.Lerp(tint, Color.white, 0.65f);
        hot.a *= opacity;
        float width = radius * 0.012f;
        for (int i = 1; i <= segments; i++)
        {
            float a = (i - 1f) / segments;
            float b = (float)i / segments;
            Vector2 end = LaunchPosition(bounds, center, burst, Mathf.Lerp(tail, progress, b));
            Color from = hot;
            Color to = hot;
            from.a *= a * a;
            to.a *= b * b;
            AddTrailSegment(mesh, start, end, width * a, width * b, from, to);
            start = end;
        }
        AddDiamond(mesh, start, width * 1.7f * opacity, hot);
    }

    private void AddSparkTrail(VertexHelper mesh, Vector2 center, Vector2 direction, float radius,
        float time, float width, Color color)
    {
        const int segments = 6;
        float tailTime = Mathf.Max(0f, time - trailLength);
        Vector2 start = Position(center, direction, radius, tailTime);
        for (int i = 1; i <= segments; i++)
        {
            float previous = (i - 1f) / segments;
            float progress = (float)i / segments;
            Vector2 end = Position(center, direction, radius, Mathf.Lerp(tailTime, time, progress));
            Color from = color;
            Color to = color;
            from.a *= previous * previous;
            to.a *= progress * progress;
            AddTrailSegment(mesh, start, end, width * previous, width * progress, from, to);
            start = end;
        }
    }

    private static void AddTrailSegment(VertexHelper mesh, Vector2 start, Vector2 end,
        float startWidth, float endWidth, Color from, Color to)
    {
        Vector2 delta = end - start;
        if (delta.sqrMagnitude < 0.001f)
            return;
        Vector2 side = new Vector2(-delta.y, delta.x).normalized;
        int index = mesh.currentVertCount;
        mesh.AddVert(start + side * startWidth, from, Vector2.zero);
        mesh.AddVert(start - side * startWidth, from, Vector2.zero);
        mesh.AddVert(end - side * endWidth, to, Vector2.zero);
        mesh.AddVert(end + side * endWidth, to, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }

    private static void AddDiamond(VertexHelper mesh, Vector2 center, float size, Color color)
    {
        int index = mesh.currentVertCount;
        mesh.AddVert(center + Vector2.up * size * 1.5f, color, Vector2.zero);
        mesh.AddVert(center + Vector2.right * size, color, Vector2.zero);
        mesh.AddVert(center + Vector2.down * size * 1.5f, color, Vector2.zero);
        mesh.AddVert(center + Vector2.left * size, color, Vector2.zero);
        mesh.AddTriangle(index, index + 1, index + 2);
        mesh.AddTriangle(index, index + 2, index + 3);
    }
}
