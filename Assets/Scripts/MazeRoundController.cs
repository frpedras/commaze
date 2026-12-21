using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Ends a maze round when a Twitch message contains its generated word.</summary>
public sealed class MazeRoundController : MonoBehaviour
{
    [SerializeField] private MazeGenerator maze;
    [SerializeField] private TwitchChatClient chat;
    [SerializeField] private MazeWinnerScreen winnerScreenPrefab;
    [SerializeField, Min(1f)] private float winnerDisplaySeconds = 6f;

    private bool roundWon;
    private MazeWinnerScreen winnerScreen;

    private void OnEnable()
    {
        if (chat != null)
            chat.MessageReceived += OnMessageReceived;
    }

    private void OnDisable()
    {
        if (chat != null)
            chat.MessageReceived -= OnMessageReceived;
        if (winnerScreen != null)
            Destroy(winnerScreen.gameObject);
        roundWon = false;
    }

    private void OnMessageReceived(TwitchChatMessage message)
    {
        string word = maze != null ? maze.GeneratedWord : null;
        if (roundWon || string.IsNullOrEmpty(word) || string.IsNullOrEmpty(message?.Message))
            return;

        if (message.Message.IndexOf(word, StringComparison.OrdinalIgnoreCase) < 0)
            return;

        if (winnerScreenPrefab == null)
        {
            Debug.LogError("Assign a Maze Winner Screen prefab to the round controller.", this);
            return;
        }

        roundWon = true;
        winnerScreen = Instantiate(winnerScreenPrefab);
        winnerScreen.SetWinner(message.Username, word);
        StartCoroutine(ReloadAfterDelay());
    }

    private IEnumerator ReloadAfterDelay()
    {
        float remaining = winnerDisplaySeconds;
        while (remaining > 0f)
        {
            winnerScreen.SetCountdown(Mathf.CeilToInt(remaining));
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
}
