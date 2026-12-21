using UnityEngine;

/// <summary>Animates the winner panel and plays the celebration chime.</summary>
public sealed class WinnerCelebration : MonoBehaviour
{
    [SerializeField] private RectTransform panel;
    [SerializeField] private AudioClip chime;
    [SerializeField, Range(0f, 1f)] private float volume = 0.35f;
    [SerializeField, Range(0.1f, 1.5f)] private float entranceSeconds = 0.65f;

    private Vector3 panelScale;
    private float started;
    private AudioSource speaker;

    private void Awake()
    {
        if (panel != null)
            panelScale = panel.localScale;
        speaker = gameObject.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        started = Time.unscaledTime;
        if (panel != null)
            panel.localScale = panelScale * 0.82f;
        if (speaker != null && chime != null)
            speaker.PlayOneShot(chime, volume);
    }

    private void Update()
    {
        if (panel == null)
            return;
        float t = Mathf.Clamp01((Time.unscaledTime - started) / Mathf.Max(0.01f, entranceSeconds));
        float u = t - 1f;
        float ease = 1f + 2.25f * u * u * u + 1.25f * u * u;
        panel.localScale = panelScale * Mathf.LerpUnclamped(0.82f, 1f, ease);
    }

    private void OnDisable()
    {
        if (panel != null)
            panel.localScale = panelScale;
        if (speaker != null)
            speaker.Stop();
    }
}
