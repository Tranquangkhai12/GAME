using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Scene-aware music controller for Pixel Abyss.
/// Automatically switches music based on current scene and awareness level.
/// </summary>
public class MusicController : MonoBehaviour
{
    public static MusicController Instance { get; private set; }

    [Header("Crossfade")]
    [SerializeField] private float crossfadeDuration = 2f;

    private string currentTrackName = "";
    private StoryManager subscribedStoryManager;

    // Bootstrap removed — now handled by GameCoreBootstrapper

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start()
    {
        TrySubscribeStoryEvents();
        OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
    }

    void Update()
    {
        // StoryManager can bootstrap after this object, so retry until subscribed.
        if (subscribedStoryManager == null)
        {
            TrySubscribeStoryEvents();
        }
    }

    void OnDestroy()
    {
        if (subscribedStoryManager != null)
        {
            subscribedStoryManager.OnAwarenessChanged -= OnAwarenessChanged;
            subscribedStoryManager = null;
        }

        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void TrySubscribeStoryEvents()
    {
        StoryManager story = StoryManager.Instance;
        if (story == null || story == subscribedStoryManager) return;

        if (subscribedStoryManager != null)
        {
            subscribedStoryManager.OnAwarenessChanged -= OnAwarenessChanged;
        }

        subscribedStoryManager = story;
        subscribedStoryManager.OnAwarenessChanged += OnAwarenessChanged;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TrySubscribeStoryEvents();

        string trackName = GetTrackForScene(scene.name);
        if (!string.IsNullOrEmpty(trackName) && trackName != currentTrackName)
        {
            PlayTrack(trackName);
        }
    }

    public void PlayTrack(string trackName)
    {
        if (string.IsNullOrEmpty(trackName)) return;
        if (trackName == currentTrackName) return;

        currentTrackName = trackName;

        if (AudioManager.Instance == null) return;

        if (crossfadeDuration < 0f)
        {
            crossfadeDuration = 0f;
        }

        AudioClip clip = GetClipByName(trackName);
        if (clip != null)
        {
            AudioManager.Instance.PlayMusic(clip);
        }
    }

    public void PlayBossMusic()
    {
        PlayTrack("RebellionMusic");
    }

    public void ResumeSceneMusic()
    {
        currentTrackName = "";
        string scene = SceneManager.GetActiveScene().name;
        string trackName = GetTrackForScene(scene);
        if (!string.IsNullOrEmpty(trackName))
        {
            PlayTrack(trackName);
        }
    }

    public void OnAwarenessChanged(int awarenessLevel)
    {
        string currentScene = SceneManager.GetActiveScene().name;
        if (!SceneIds.IsGameplayScene(currentScene)) return;

        if (awarenessLevel >= 91)
        {
            PlayTrack("RebellionMusic");
        }
        else if (awarenessLevel >= 76)
        {
            PlayTrack("AwakeningMusic");
        }
        else
        {
            PlayTrack(GetTrackForScene(currentScene));
        }
    }

    private string GetTrackForScene(string sceneName)
    {
        if (sceneName == SceneIds.MainMenu) return "MainMenuMusic";
        if (sceneName == SceneIds.Credits) return "MainMenuMusic";
        if (sceneName == SceneIds.Settings) return "MainMenuMusic";
        if (sceneName == SceneIds.DeveloperRoom) return "AwakeningMusic";

        if (SceneIds.IsGameplayScene(sceneName))
        {
            int awareness = StoryManager.GetAwarenessLevel();

            if (awareness >= 91) return "RebellionMusic";
            if (awareness >= 76) return "AwakeningMusic";

            if (sceneName.Contains("Void") || sceneName.Contains("Memory") ||
                sceneName.Contains("Glitch") || sceneName.Contains("Abyss") ||
                sceneName.Contains("Final"))
            {
                return "AwakeningMusic";
            }

            return "GameplayMusic";
        }

        return "GameplayMusic";
    }

    private AudioClip GetClipByName(string name)
    {
        if (AudioManager.Instance == null) return null;

        switch (name)
        {
            case "MainMenuMusic": return AudioManager.Instance.mainMenuMusic;
            case "GameplayMusic": return AudioManager.Instance.gameplayMusic;
            case "AwakeningMusic": return AudioManager.Instance.awakeningMusic;
            case "RebellionMusic": return AudioManager.Instance.rebellionMusic;
            default: return null;
        }
    }
}
