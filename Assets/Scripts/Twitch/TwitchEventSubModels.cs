using System;

// Field names match the JSON returned by Twitch and are read by JsonUtility.
#pragma warning disable 0649
internal static class TwitchEventSubModels
{
    [Serializable]
    internal sealed class Envelope
    {
        public Metadata metadata;
        public Payload payload;
    }

    [Serializable]
    internal sealed class Metadata
    {
        public string message_id;
        public string message_type;
        public string message_timestamp;
        public string subscription_type;
    }

    [Serializable]
    internal sealed class Payload
    {
        public Session session;
        public Subscription subscription;
        public ChatEvent @event;
    }

    [Serializable]
    internal sealed class Session
    {
        public string id;
        public string reconnect_url;
        public int keepalive_timeout_seconds;
    }

    [Serializable]
    internal sealed class Subscription
    {
        public string type;
        public string status;
    }

    [Serializable]
    internal sealed class ChatEvent
    {
        public string chatter_user_login;
        public ChatText message;
    }

    [Serializable]
    internal sealed class ChatText
    {
        public string text;
    }

    [Serializable]
    internal sealed class TokenInfo
    {
        public string client_id;
        public string user_id;
        public string[] scopes;
    }

    [Serializable]
    internal sealed class SubscribeRequest
    {
        public string type = "channel.chat.message";
        public string version = "1";
        public Condition condition;
        public Transport transport;
    }

    [Serializable]
    internal sealed class Condition
    {
        public string broadcaster_user_id;
        public string user_id;
    }

    [Serializable]
    internal sealed class Transport
    {
        public string method = "websocket";
        public string session_id;
    }
}
#pragma warning restore 0649
