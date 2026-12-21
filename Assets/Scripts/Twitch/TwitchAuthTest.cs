
using UnityEngine;
using TwitchSDK;
using TwitchSDK.Interop;
using System.Collections;

public class TwitchAuthTest : MonoBehaviour
{
    private bool loginStarted;

    private IEnumerator Start()
    {
        Debug.Log("Checking Twitch authentication...");

        var authTask = Twitch.API.GetAuthState();

        while (!authTask.IsCompleted)
            yield return null;

        if (authTask.Exception != null)
        {
            Debug.LogError(authTask.Exception);
            yield break;
        }

        var state = authTask.MaybeResult;

        if (state.Status == AuthStatus.LoggedIn)
        {
            Debug.Log("Already authenticated with Twitch!");
            yield break;
        }

        Debug.Log("Starting Twitch login...");

        var loginTask = Twitch.API.GetAuthenticationInfo(
            new[] { new TwitchOAuthScope("user:read:chat") }
        );

        while (!loginTask.IsCompleted)
            yield return null;

        if (loginTask.Exception != null)
        {
            Debug.LogError(loginTask.Exception);
            yield break;
        }

        var info = loginTask.MaybeResult;

        if (info != null)
        {
            Debug.Log("Open this URL: " + info.Uri);
            Debug.Log("Enter this code: " + info.UserCode);

            Application.OpenURL(info.Uri.ToString());
        }

        Debug.Log("Waiting for Twitch authorization...");
    }
}
