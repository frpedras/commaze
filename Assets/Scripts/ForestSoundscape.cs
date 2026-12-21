using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Keep the Forest soundtrack playing when a maze round reloads.</summary>
public sealed class ForestSoundscape : MonoBehaviour
{
    [SerializeField] private AudioClip soundtrack;
    [SerializeField, Range(0f, 1f)] private float volume = .85f;
    private static ForestSoundscape instance;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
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
        if (mode == LoadSceneMode.Single && scene.name != "Forest") Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        instance = null;
    }
}
