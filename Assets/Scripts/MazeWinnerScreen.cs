using UnityEngine;
using UnityEngine.UI;

/// <summary>Populates the editable winner screen prefab with round results.</summary>
public sealed class MazeWinnerScreen : MonoBehaviour
{
    [SerializeField] private Text winnerText;
    [SerializeField] private Text wordText;
    [SerializeField] private Text countdownText;

    public void SetWinner(string username, string word)
    {
        winnerText.text = $"Congratulations, {username}!";
        wordText.text = $"The word was {word}";
    }

    public void SetCountdown(int seconds)
    {
        countdownText.text = $"New maze in {seconds}s";
    }
}
