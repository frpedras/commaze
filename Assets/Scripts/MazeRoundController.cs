using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Ends a maze round when a Twitch message contains its generated word.</summary>
public sealed class MazeRoundController : MonoBehaviour
{
    [SerializeField] private MazeGenerator maze;
    [SerializeField] private TwitchChatClient chat;
    [SerializeField, Min(1f)] private float winnerDisplaySeconds = 6f;

    private bool roundWon;
    private Text countdown;
    private GameObject winnerCanvas;

    private void OnEnable()
    {
        if (chat != null)
            chat.MessageReceived += OnMessageReceived;
    }

    private void OnDisable()
    {
        if (chat != null)
            chat.MessageReceived -= OnMessageReceived;
        if (winnerCanvas != null)
            Destroy(winnerCanvas);
        roundWon = false;
    }

    private void OnMessageReceived(TwitchChatMessage message)
    {
        string word = maze != null ? maze.GeneratedWord : null;
        if (roundWon || string.IsNullOrEmpty(word) || string.IsNullOrEmpty(message?.Message))
            return;

        if (message.Message.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0)
            return;

        // The first matching message wins, even if several arrive in the same frame.
        roundWon = true;
        ShowWinner(message.Username, word);
        StartCoroutine(ReloadAfterDelay());
    }

    private IEnumerator ReloadAfterDelay()
    {
        float remaining = winnerDisplaySeconds;
        while (remaining > 0f)
        {
            countdown.text = $"New maze in {Mathf.CeilToInt(remaining)}s";
            yield return null;
            remaining -= Time.unscaledDeltaTime;
        }

        int buildIndex = gameObject.scene.buildIndex;
        if (buildIndex < 0)
        {
            Debug.LogError("Cannot reload this maze: add its scene to the Unity build scene list.", this);
            yield break;
        }
        SceneManager.LoadSceneAsync(buildIndex, LoadSceneMode.Single);
    }

    private void ShowWinner(string username, string word)
    {
        var canvasObject = new GameObject("Round Winner Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        winnerCanvas = canvasObject;
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        var background = CreateImage("Background", canvasObject.transform, Vector2.zero, Vector2.one,
            new Color(0.025f, 0.035f, 0.075f, 1f));
        var panel = CreateImage("Winner Panel", background, new Vector2(0.16f, 0.27f), new Vector2(0.84f, 0.73f),
            new Color(0.075f, 0.10f, 0.18f, 1f));
        CreateImage("Accent", panel, new Vector2(0f, 0.975f), Vector2.one, new Color(0.36f, 0.88f, 0.78f, 1f));
        CreateText("Heading", panel, new Vector2(0.04f, 0.72f), new Vector2(0.96f, 0.94f),
            "WORD FOUND!", 48, FontStyle.Bold, new Color(0.36f, 0.88f, 0.78f));
        CreateText("Winner", panel, new Vector2(0.04f, 0.43f), new Vector2(0.96f, 0.71f),
            $"Congratulations, {username}!", 52, FontStyle.Bold, Color.white);
        CreateText("Word", panel, new Vector2(0.04f, 0.23f), new Vector2(0.96f, 0.43f),
            $"The word was {word}", 34, FontStyle.Normal, Color.white);
        countdown = CreateText("Countdown", panel, new Vector2(0.04f, 0.04f), new Vector2(0.96f, 0.22f),
            "", 28, FontStyle.Normal, new Color(0.68f, 0.75f, 0.84f));
    }

    private static RectTransform CreateImage(string name, Transform parent, Vector2 min, Vector2 max, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private static Text CreateText(string name, Transform parent, Vector2 min, Vector2 max,
        string value, int size, FontStyle style, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
        var rect = obj.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var text = obj.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = size;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.supportRichText = false;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 12;
        text.resizeTextMaxSize = size;
        text.raycastTarget = false;
        text.text = value;
        return text;
    }
}
