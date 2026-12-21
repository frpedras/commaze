using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Passes a warm halo across UI text at regular intervals.</summary>
public sealed class WinnerTextGlow : BaseMeshEffect
{
    [SerializeField] private Color glowColor = new Color(1f, 0.72f, 0.28f);
    [SerializeField, Range(1f, 10f)] private float interval = 4.5f;
    [SerializeField, Range(0.3f, 2f)] private float sweepSeconds = 1.2f;
    [SerializeField, Range(1f, 8f)] private float radius = 4f;
    [SerializeField, Range(0f, 1f)] private float strength = 0.24f;
    [SerializeField, Range(0f, 2f)] private float delay = 0.8f;

    private readonly List<UIVertex> original = new List<UIVertex>();
    private readonly List<UIVertex> glow = new List<UIVertex>();
    private float started;
    private bool wasSweeping;

    protected override void OnEnable()
    {
        base.OnEnable();
        started = Time.unscaledTime;
        wasSweeping = false;
    }

    private float SweepProgress()
    {
        float elapsed = Time.unscaledTime - started - delay;
        if (elapsed < 0f)
            return -1f;
        float phase = Mathf.Repeat(elapsed, Mathf.Max(interval, sweepSeconds + 0.1f));
        return phase < sweepSeconds ? phase / sweepSeconds : -1f;
    }

    private void Update()
    {
        if (!Application.isPlaying || graphic == null)
            return;
        bool sweeping = SweepProgress() >= 0f;
        if (sweeping || wasSweeping)
            graphic.SetVerticesDirty();
        wasSweeping = sweeping;
    }

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || !Application.isPlaying)
            return;
        float progress = SweepProgress();
        if (progress < 0f)
            return;

        original.Clear();
        glow.Clear();
        mesh.GetUIVertexStream(original);
        if (original.Count == 0)
            return;

        float min = float.MaxValue;
        float max = float.MinValue;
        foreach (UIVertex vertex in original)
        {
            min = Mathf.Min(min, vertex.position.x);
            max = Mathf.Max(max, vertex.position.x);
        }
        float width = Mathf.Max(1f, max - min);
        float center = Mathf.Lerp(-0.2f, 1.2f, progress);
        for (int direction = 0; direction < 8; direction++)
        {
            float angle = direction * Mathf.PI * 0.25f;
            Vector3 offset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
            foreach (UIVertex source in original)
            {
                float x = (source.position.x - min) / width;
                float wave = Mathf.Clamp01(1f - Mathf.Abs(x - center) / 0.22f);
                Color c = glowColor;
                c.a *= strength * wave * wave * (source.color.a / 255f);
                UIVertex vertex = source;
                vertex.position += offset;
                vertex.color = c;
                glow.Add(vertex);
            }
        }
        glow.AddRange(original);
        mesh.Clear();
        mesh.AddUIVertexTriangleStream(glow);
    }
}
