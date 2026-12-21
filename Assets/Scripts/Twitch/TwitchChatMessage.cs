using System;

/// <summary>A chat message received from Twitch EventSub.</summary>
public sealed class TwitchChatMessage
{
    public string Username { get; }
    public string Message { get; }
    public DateTimeOffset? Timestamp { get; }

    public TwitchChatMessage(string username, string message, DateTimeOffset? timestamp)
    {
        Username = username;
        Message = message;
        Timestamp = timestamp;
    }
}
