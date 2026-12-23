using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Ends a maze round and advances to the next playable scene.</summary>
public sealed class MazeRoundController : MonoBehaviour
{
    [SerializeField] private MazeGenerator maze;
    [SerializeField] private TwitchChatClient chat;
    [SerializeField] private MazeWinnerScreen winnerScreenPrefab;
    [SerializeField, Min(1f)] private float winnerDisplaySeconds = 6f;
    [SerializeField] private KeyCode testWinKey = KeyCode.F8;

    private bool roundWon;
    private MazeWinnerScreen winnerScreen;
    private float remainingDisplaySeconds;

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

        CompleteRound(message.Username, word);
    }

    private void Update()
    {
        if (Input.GetKeyDown(testWinKey))
        {
            if (roundWon)
            {
                remainingDisplaySeconds = Mathf.Min(remainingDisplaySeconds, 1f);
                return;
            }

            string word = maze != null ? maze.GeneratedWord : null;
            if (!string.IsNullOrEmpty(word))
                CompleteRound("TestUser", word);
        }
    }

    private void CompleteRound(string username, string word)
    {
        if (roundWon)
            return;

        if (winnerScreenPrefab == null)
        {
            Debug.LogError("Assign a Maze Winner Screen prefab to the round controller.", this);
            return;
        }

        roundWon = true;
        remainingDisplaySeconds = winnerDisplaySeconds;
        winnerScreen = Instantiate(winnerScreenPrefab);
        winnerScreen.SetWinner(username, word);
        StartCoroutine(AdvanceAfterDelay());
    }

    private IEnumerator AdvanceAfterDelay()
    {
        while (remainingDisplaySeconds > 0f)
        {
            winnerScreen.SetCountdown(Mathf.CeilToInt(remainingDisplaySeconds));
            yield return null;
            remainingDisplaySeconds -= Time.unscaledDeltaTime;
        }

        int nextIndex = FindNextMazeScene(gameObject.scene.buildIndex);
        if (nextIndex < 0)
        {
            Debug.LogError("No maze scenes are enabled in the Unity build scene list.", this);
            yield break;
        }
        SceneManager.LoadSceneAsync(nextIndex, LoadSceneMode.Single);
    }

    private static int FindNextMazeScene(int currentIndex)
    {
        int count = SceneManager.sceneCountInBuildSettings;
        for (int step = 1; step <= count; step++)
        {
            int index = (currentIndex + step) % count;
            string path = SceneUtility.GetScenePathByBuildIndex(index);
            if (!string.IsNullOrEmpty(path) &&
                !string.Equals(System.IO.Path.GetFileNameWithoutExtension(path), "Twitch Login Scene",
                    StringComparison.OrdinalIgnoreCase))
                return index;
        }
        return -1;
    }
}
