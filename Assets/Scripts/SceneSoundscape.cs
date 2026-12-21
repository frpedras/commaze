using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Keep the current level's soundtrack playing when a maze round reloads.</summary>
public sealed class SceneSoundscape : MonoBehaviour
{
    [SerializeField] private AudioClip soundtrack;
    [SerializeField, Range(0f, 1f)] private float volume = .85f;
    private static SceneSoundscape instance;
    private string sceneName;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            if (instance.sceneName == gameObject.scene.name)
            {
                Destroy(gameObject);
                return;
            }
            instance.GetComponent<AudioSource>().Stop();
            Destroy(instance.gameObject);
        }
        instance = this;
        sceneName = gameObject.scene.name;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.loop = true;
        source.volume = volume;
        source.clip = soundtrack;
        if (soundtrack != null) source.Play();
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && scene.name != sceneName) Destroy(gameObject);
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }
}
