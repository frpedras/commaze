using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Reveals each maze as its title appears.</summary>
public sealed class MazeIntroScreen : MonoBehaviour
{
    private RawImage curtain;
    private CanvasGroup titles;
    private RectTransform titlePanel;

    public static void Show(string sceneName)
    {
        var root = new GameObject("Maze Intro", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(MazeIntroScreen));
        root.GetComponent<MazeIntroScreen>().Build(sceneName);
    }

    private void Build(string sceneName)
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        CanvasScaler scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform backdrop = MakeRect("Black curtain", transform);
        Stretch(backdrop);
        curtain = backdrop.gameObject.AddComponent<RawImage>();
        curtain.texture = Texture2D.whiteTexture;
        curtain.color = Color.black;
        curtain.raycastTarget = false;

        titlePanel = MakeRect("Title", transform);
        titlePanel.anchorMin = titlePanel.anchorMax = new Vector2(0.5f, 0.5f);
        titlePanel.sizeDelta = new Vector2(1400, 300);
        titles = titlePanel.gameObject.AddComponent<CanvasGroup>();
        titles.blocksRaycasts = false;

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Color gold = new Color(1f, 0.79f, 0.43f);
        Text welcome = MakeText("Welcome", titlePanel, font, "W E L C O M E   T O", 38,
            gold, new Vector2(0, 85), new Vector2(1200, 70));
        Text level = MakeText("Level name", titlePanel, font, LevelName(sceneName), 96,
            Color.white, new Vector2(0, -8), new Vector2(1380, 130));
        level.fontStyle = FontStyle.Bold;
        level.resizeTextForBestFit = true;
        level.resizeTextMinSize = 42;
        level.resizeTextMaxSize = 96;
        welcome.gameObject.AddComponent<WinnerTextGlow>();
        level.gameObject.AddComponent<WinnerTextGlow>();

        RectTransform rule = MakeRect("Gold rule", titlePanel);
        rule.anchorMin = rule.anchorMax = new Vector2(0.5f, 0.5f);
        rule.anchoredPosition = new Vector2(0, -100);
        rule.sizeDelta = new Vector2(340, 2);
        Image line = rule.gameObject.AddComponent<Image>();
        line.color = gold;
        line.raycastTarget = false;
        StartCoroutine(Animate());
    }

    private IEnumerator Animate()
    {
        titles.alpha = 0f;
        curtain.color = Color.black;
        // Let the first opaque frame render before starting the hold.
        yield return null;
        yield return new WaitForSecondsRealtime(1.25f);

        float elapsed = 0f;
        const float duration = 4.2f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            float entrance = Smooth(elapsed / 0.55f);
            float reveal = Smooth((elapsed - 0.55f) / 1.5f);
            float exit = Smooth((elapsed - 3.25f) / 0.95f);
            titles.alpha = entrance * (1f - exit);
            titlePanel.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, entrance);
            curtain.color = new Color(0, 0, 0, 1f - reveal);
            yield return null;
        }
        Destroy(gameObject);
    }

    private static float Smooth(float value)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(value));
    }

    private static string LevelName(string sceneName)
    {
        switch (sceneName)
        {
            case "Egypt": return "Sandy Walls";
            case "Forest": return "Forest Maze";
            case "Snowy Village": return "Snowy Village";
            case "Enchanted Library": return "Enchanted Library";
            case "Rainy Cafe": return "Rainy Cafe";
            case "Pyramid Interior": return "Pyramid Interior";
            case "Windows 98 Maze": return "Windows 98 Maze";
            default: return sceneName;
        }
    }

    private static RectTransform MakeRect(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static Text MakeText(string name, Transform parent, Font font, string value,
        int size, Color color, Vector2 position, Vector2 dimensions)
    {
        RectTransform rect = MakeRect(name, parent);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = dimensions;
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }
}
