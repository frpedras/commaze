using UnityEngine;

/// <summary>Optional example. Add beside TwitchChatClient to log received messages.</summary>
[RequireComponent(typeof(TwitchChatClient))]
public sealed class TwitchChatExample : MonoBehaviour
{
    private TwitchChatClient client;

    private void OnEnable()
    {
        client = GetComponent<TwitchChatClient>();
        client.MessageReceived += OnMessageReceived;
    }

    private void OnDisable()
    {
        if (client != null)
            client.MessageReceived -= OnMessageReceived;
    }

    private void OnMessageReceived(TwitchChatMessage message)
    {
        Debug.Log($"Twitch [{message.Timestamp:O}] {message.Username}: {message.Message}", this);
    }
}
