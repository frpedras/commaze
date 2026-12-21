using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>Receives chat from the Twitch account whose token is supplied at runtime.</summary>
public sealed class TwitchChatClient : MonoBehaviour
{
    public event Action<TwitchChatMessage> MessageReceived;

    private const string SocketUrl = "wss://eventsub.wss.twitch.tv/ws";
    private const string ValidateUrl = "https://id.twitch.tv/oauth2/validate";
    private const string SubscribeUrl = "https://api.twitch.tv/helix/eventsub/subscriptions";

    private sealed class Connection
    {
        public readonly CancellationTokenSource Cancellation = new CancellationTokenSource();
        public readonly ConcurrentQueue<Action> Pending = new ConcurrentQueue<Action>();
        public readonly HashSet<string> SeenIds = new HashSet<string>();
        public readonly Queue<string> RecentIds = new Queue<string>();
        public Task Work;
    }

    private sealed class ConfigurationException : Exception
    {
        public ConfigurationException(string message) : base(message) { }
    }

    private Connection connection;

    private void OnEnable() => StartConnection();
    private void OnDisable() => StopConnection();

    /// <summary>Starts receiving using the runtime TWITCH_USER_ACCESS_TOKEN environment variable.</summary>
    public void StartConnection()
    {
        if (connection != null)
        {
            if (!connection.Work.IsCompleted)
                return;
            StopConnection();
        }
#if UNITY_WEBGL && !UNITY_EDITOR
        Debug.LogError("TwitchChatClient requires a platform with .NET WebSocket support.", this);
#else
        var token = Environment.GetEnvironmentVariable("TWITCH_USER_ACCESS_TOKEN");
        if (string.IsNullOrWhiteSpace(token))
        {
            Debug.LogWarning("TwitchChatClient: TWITCH_USER_ACCESS_TOKEN is not set.", this);
            return;
        }

        var current = new Connection();
        connection = current;
        current.Work = Task.Run(() => RunAsync(current, token.Trim()));
#endif
    }

    public void StopConnection()
    {
        var current = connection;
        if (current == null)
            return;

        connection = null;
        current.Cancellation.Cancel();
        // Dispose after the worker has finished using the token.
        current.Work.ContinueWith(_ => current.Cancellation.Dispose(), TaskScheduler.Default);
    }

    private void Update()
    {
        var current = connection;
        if (current == null)
            return;

        while (connection == current && current.Pending.TryDequeue(out var action))
            action();
    }

    private static void Report(Connection current, string message)
    {
        current.Pending.Enqueue(() => Debug.LogWarning("TwitchChatClient: " + message));
    }

    private async Task RunAsync(Connection current, string token)
    {
        var cancellation = current.Cancellation.Token;
        using (var http = new HttpClient { Timeout = TimeSpan.FromSeconds(15) })
        {
            int failures = 0;
            while (!cancellation.IsCancellationRequested)
            {
                try
                {
                    var identity = await ValidateAsync(http, token, cancellation).ConfigureAwait(false);
                    await ListenAsync(current, http, token, identity, () => failures = 0, cancellation)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
                {
                    return;
                }
                catch (ConfigurationException error)
                {
                    Report(current, error.Message);
                    return;
                }
                catch (Exception error)
                {
                    // Avoid logging request details or credentials.
                    Report(current, "Connection interrupted (" + error.GetType().Name + "). Retrying.");
                }

                failures++;
                int delay = Math.Min(30, 1 << Math.Min(failures - 1, 5));
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(delay), cancellation).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
                {
                    return;
                }
            }
        }
    }

    private static async Task<TwitchEventSubModels.TokenInfo> ValidateAsync(
        HttpClient http, string token, CancellationToken cancellation)
    {
        using (var request = new HttpRequestMessage(HttpMethod.Get, ValidateUrl))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("OAuth", token);
            using (var response = await http.SendAsync(request, cancellation).ConfigureAwait(false))
            {
                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    throw new ConfigurationException("The Twitch user token is invalid or expired.");
                response.EnsureSuccessStatusCode();
                var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                var info = JsonUtility.FromJson<TwitchEventSubModels.TokenInfo>(json);
                if (info == null || string.IsNullOrEmpty(info.client_id) || string.IsNullOrEmpty(info.user_id))
                    throw new ConfigurationException("A Twitch user access token is required.");
                if (info.scopes == null || Array.IndexOf(info.scopes, "user:read:chat") < 0)
                    throw new ConfigurationException("The token requires the user:read:chat scope.");
                return info;
            }
        }
    }

    private static async Task SubscribeAsync(HttpClient http, string token,
        TwitchEventSubModels.TokenInfo identity, string sessionId, CancellationToken cancellation)
    {
        var body = new TwitchEventSubModels.SubscribeRequest
        {
            condition = new TwitchEventSubModels.Condition
            {
                broadcaster_user_id = identity.user_id,
                user_id = identity.user_id
            },
            transport = new TwitchEventSubModels.Transport { session_id = sessionId }
        };
        using (var request = new HttpRequestMessage(HttpMethod.Post, SubscribeUrl))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Add("Client-Id", identity.client_id);
            request.Content = new StringContent(JsonUtility.ToJson(body), Encoding.UTF8, "application/json");
            using (var response = await http.SendAsync(request, cancellation).ConfigureAwait(false))
            {
                int status = (int)response.StatusCode;
                if (status >= 400 && status < 500 && status != 429)
                    throw new ConfigurationException("Twitch rejected the chat subscription (HTTP " + status + ").");
                response.EnsureSuccessStatusCode();
            }
        }
    }

    private async Task ListenAsync(Connection current, HttpClient http, string token,
        TwitchEventSubModels.TokenInfo identity, Action subscribed, CancellationToken cancellation)
    {
        ClientWebSocket socket = new ClientWebSocket();
        try
        {
            await socket.ConnectAsync(new Uri(SocketUrl), cancellation).ConfigureAwait(false);
            var welcome = await ReceiveAsync(socket, 10, cancellation).ConfigureAwait(false);
            int timeout = GetWelcomeTimeout(welcome);
            await SubscribeAsync(http, token, identity, welcome.payload.session.id, cancellation).ConfigureAwait(false);
            subscribed();
            var nextValidation = DateTimeOffset.UtcNow.AddMinutes(50);

            while (!cancellation.IsCancellationRequested)
            {
                var envelope = await ReceiveAsync(socket, timeout + 2, cancellation).ConfigureAwait(false);
                if (DateTimeOffset.UtcNow >= nextValidation)
                {
                    await ValidateAsync(http, token, cancellation).ConfigureAwait(false);
                    nextValidation = DateTimeOffset.UtcNow.AddMinutes(50);
                }

                switch (envelope.metadata?.message_type)
                {
                    case "notification":
                        if (envelope.metadata.subscription_type == "channel.chat.message")
                            EnqueueMessage(current, envelope);
                        break;
                    case "session_reconnect":
                        var url = envelope.payload?.session?.reconnect_url;
                        if (!Uri.TryCreate(url, UriKind.Absolute, out var reconnectUri) || reconnectUri.Scheme != "wss")
                            throw new IOException("Missing reconnect URL.");
                        var replacement = new ClientWebSocket();
                        try
                        {
                            using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
                            {
                                deadline.CancelAfter(TimeSpan.FromSeconds(10));
                                await replacement.ConnectAsync(reconnectUri, deadline.Token).ConfigureAwait(false);
                                var handoff = await ReceiveAsync(replacement, 10, deadline.Token).ConfigureAwait(false);
                                timeout = GetWelcomeTimeout(handoff);
                            }
                        }
                        catch
                        {
                            replacement.Dispose();
                            throw;
                        }
                        socket.Dispose();
                        socket = replacement;
                        break;
                    case "revocation":
                        throw new ConfigurationException("Twitch revoked the chat subscription. Check the token and channel access.");
                }
            }
        }
        finally
        {
            socket.Dispose();
        }
    }

    private static int GetWelcomeTimeout(TwitchEventSubModels.Envelope envelope)
    {
        if (envelope?.metadata?.message_type != "session_welcome" ||
            string.IsNullOrEmpty(envelope.payload?.session?.id))
            throw new IOException("Expected an EventSub welcome message.");
        int timeout = envelope.payload.session.keepalive_timeout_seconds;
        return timeout > 0 ? timeout : 10;
    }

    private static async Task<TwitchEventSubModels.Envelope> ReceiveAsync(
        ClientWebSocket socket, int timeout, CancellationToken cancellation)
    {
        using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
        using (var message = new MemoryStream())
        {
            deadline.CancelAfter(TimeSpan.FromSeconds(timeout));
            var buffer = new byte[8192];
            WebSocketReceiveResult result;
            do
            {
                result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), deadline.Token).ConfigureAwait(false);
                if (result.MessageType != WebSocketMessageType.Text)
                    throw new IOException("EventSub socket closed or returned a non-text message.");
                message.Write(buffer, 0, result.Count);
                if (message.Length > 1024 * 1024)
                    throw new IOException("EventSub message exceeded the size limit.");
            } while (!result.EndOfMessage);

            var envelope = JsonUtility.FromJson<TwitchEventSubModels.Envelope>(Encoding.UTF8.GetString(message.ToArray()));
            if (envelope?.metadata == null)
                throw new IOException("Invalid EventSub message.");
            return envelope;
        }
    }

    private void EnqueueMessage(Connection current, TwitchEventSubModels.Envelope envelope)
    {
        var chat = envelope.payload?.@event;
        if (string.IsNullOrEmpty(chat?.chatter_user_login) || chat.message?.text == null)
            return;

        // EventSub may deliver the same notification more than once.
        var id = envelope.metadata.message_id;
        if (!string.IsNullOrEmpty(id))
        {
            if (!current.SeenIds.Add(id))
                return;
            current.RecentIds.Enqueue(id);
            if (current.RecentIds.Count > 1024)
                current.SeenIds.Remove(current.RecentIds.Dequeue());
        }

        DateTimeOffset? timestamp = null;
        if (DateTimeOffset.TryParse(envelope.metadata.message_timestamp, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
            timestamp = parsed;
        var message = new TwitchChatMessage(chat.chatter_user_login, chat.message.text, timestamp);
        current.Pending.Enqueue(() => MessageReceived?.Invoke(message));
    }
}
