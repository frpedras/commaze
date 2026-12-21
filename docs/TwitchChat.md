# Twitch chat

The **Twitch Chat** GameObject in SampleScene starts a read-only EventSub connection when enabled. The token's user is also the channel being read. The client obtains the application and user IDs from Twitch's token validation response.

## Local setup

1. Register a Twitch application in the [developer console](https://dev.twitch.tv/console/apps).
2. Obtain a Twitch **user access token** for your channel account with the `user:read:chat` scope. Twitch documents testing with the Twitch CLI in its [authentication guide](https://dev.twitch.tv/docs/chat/authenticating/). The CLI can generate a test token with `twitch token --user-token --scopes "user:read:chat"`.
3. Set `TWITCH_USER_ACCESS_TOKEN` in the environment of the Unity Editor process. Close an already running Editor before launching it with the variable set. Do not put the token in a Unity asset or commit it to source control.
4. Open SampleScene and enter Play mode. Add the **TwitchChatExample** component to the Twitch Chat object to see messages in the Console.

For example, launch the Editor from PowerShell after entering the token at the prompt:

```powershell
$token = Read-Host "Twitch user access token" -AsSecureString
$env:TWITCH_USER_ACCESS_TOKEN = [System.Net.NetworkCredential]::new("", $token).Password
& "C:\Program Files\Unity\Hub\Editor\6000.5.3f1\Editor\Unity.exe" -projectPath "C:\Users\frped\Documents\commaze"
Remove-Item Env:TWITCH_USER_ACCESS_TOKEN
```

The process inherits the token. The final command runs after the Editor exits. Obtain a fresh token and relaunch if it expires. This local setup does not implement interactive OAuth or token refresh.

## Subscribe from a component

```csharp
using UnityEngine;

public class ChatListener : MonoBehaviour
{
    [SerializeField] private TwitchChatClient client;

    private void OnEnable() => client.MessageReceived += HandleMessage;
    private void OnDisable() => client.MessageReceived -= HandleMessage;

    private void HandleMessage(TwitchChatMessage message)
    {
        Debug.Log($"{message.Username}: {message.Message}");
    }
}
```

Assign the Twitch Chat object to the listener's client field. Events run on Unity's main thread. `Username` is the Twitch login, `Message` is plain text, and `Timestamp` is the nullable UTC EventSub notification timestamp. This timestamp describes the notification and may differ slightly from the time the chatter sent the message.

The client retries interrupted connections and handles Twitch-requested reconnects. Messages sent while disconnected may be lost. It supports desktop platforms with .NET WebSocket support. WebGL requires a different transport. The example logs chat content when attached.
