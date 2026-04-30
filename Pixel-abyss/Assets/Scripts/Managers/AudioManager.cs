using UnityEngine;
using System.Collections.Generic;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    
    [Header("SFX")]
    public AudioClip jumpSFX;
    public AudioClip dashSFX;
    public AudioClip attackSFX;
    public AudioClip hurtSFX;
    public AudioClip deathSFX;
    public AudioClip dialogueSFX;
    public AudioClip achievementSFX;
    public AudioClip enemyHurtSFX;
    
    [Header("Music")]
    public AudioClip mainMenuMusic;
    public AudioClip gameplayMusic;
    public AudioClip awakeningMusic;
    public AudioClip rebellionMusic;
    
    private AudioSource sfxSource;
    private AudioSource musicSource;

    // Volume settings
    private float masterVolume = 1f;
    private float sfxVolume = 1f;
    private float musicVolume = 1f;
    
    void Awake()
    {
        if (Instance != null && Instance != this) 
        { 
            Destroy(gameObject); 
            return; 
        }
        
        Instance = this;
        DontDestroyOnLoad(gameObject);
        
        sfxSource = gameObject.AddComponent<AudioSource>();
        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        
        // Load saved volumes
        masterVolume = PlayerPrefs.GetFloat("PA_MASTER_VOLUME", 1f);
        sfxVolume = PlayerPrefs.GetFloat("PA_SFX_VOLUME", 1f);
        musicVolume = PlayerPrefs.GetFloat("PA_MUSIC_VOLUME", 1f);
        
        ApplyVolumes();
        LoadClipsFromResources();
    }

    /// <summary>
    /// Load audio clips from Resources/Audio/ if not already assigned (e.g. via prefab).
    /// This ensures the auto-bootstrapped AudioManager has all its clips.
    /// </summary>
    private void LoadClipsFromResources()
    {
        if (jumpSFX == null) jumpSFX = Resources.Load<AudioClip>("Audio/Jump");
        if (dashSFX == null) dashSFX = Resources.Load<AudioClip>("Audio/Dash");
        if (attackSFX == null) attackSFX = Resources.Load<AudioClip>("Audio/Attack");
        if (hurtSFX == null) hurtSFX = Resources.Load<AudioClip>("Audio/Hurt");
        if (deathSFX == null) deathSFX = Resources.Load<AudioClip>("Audio/Death");
        if (dialogueSFX == null) dialogueSFX = Resources.Load<AudioClip>("Audio/DialogueBlip");
        if (achievementSFX == null) achievementSFX = Resources.Load<AudioClip>("Audio/Achievement");
        if (enemyHurtSFX == null) enemyHurtSFX = Resources.Load<AudioClip>("Audio/EnemyHurt");
        if (mainMenuMusic == null) mainMenuMusic = Resources.Load<AudioClip>("Audio/MainMenuMusic");
        if (gameplayMusic == null) gameplayMusic = Resources.Load<AudioClip>("Audio/GameplayMusic");
        if (awakeningMusic == null) awakeningMusic = Resources.Load<AudioClip>("Audio/AwakeningMusic");
        if (rebellionMusic == null) rebellionMusic = Resources.Load<AudioClip>("Audio/RebellionMusic");
    }
    
    private void ApplyVolumes()
    {
        AudioListener.volume = masterVolume;
        sfxSource.volume = sfxVolume;
        musicSource.volume = musicVolume;
    }

    // Support for existing code calling PlaySFX(AudioClip)
    public void PlaySFX(AudioClip clip)
    {
        if (clip != null) sfxSource.PlayOneShot(clip, sfxVolume);
    }
    
    // Support for code calling PlaySFX("string") - STATIC accessible
    public static void PlaySFX(string name)
    {
        if (Instance == null) return;
        Instance.PlaySFXByName(name);
    }

    public void PlaySFXByName(string name)
    {
        AudioClip clip = null;
        switch (name.ToLower())
        {
            case "jump": clip = jumpSFX; break;
            case "dash": clip = dashSFX; break;
            case "attack": clip = attackSFX; break;
            case "hurt": clip = hurtSFX; break;
            case "enemyhurt": clip = enemyHurtSFX ?? hurtSFX; break; 
            case "enemydeath": clip = deathSFX; break;
            case "death": clip = deathSFX; break;
            case "dialogueblip": clip = dialogueSFX; break;
            case "achievement": clip = achievementSFX; break;
            case "levelup": clip = achievementSFX; break;
            case "magic": clip = attackSFX; break;
            case "collect": clip = achievementSFX; break;
            case "checkpoint": clip = achievementSFX; break;
            default: 
                // Don't log warning every time to avoid spam if audio is missing
                return;
        }
        
        if (clip != null) sfxSource.PlayOneShot(clip, sfxVolume);
    }
    
    public void PlayMusic(AudioClip clip)
    {
        if (musicSource.clip == clip) return;
        musicSource.clip = clip;
        musicSource.Play();
    }
    
    // Volume Controls called by SettingsUI - STATIC accessible
    public static void SetMasterVolume(float value)
    {
        if (Instance != null)
        {
            Instance.masterVolume = value;
            AudioListener.volume = value;
            PlayerPrefs.SetFloat("PA_MASTER_VOLUME", value);
        }
    }

    public static void SetSFXVolume(float value)
    {
        if (Instance != null)
        {
            Instance.sfxVolume = value;
            Instance.sfxSource.volume = value;
            PlayerPrefs.SetFloat("PA_SFX_VOLUME", value);
        }
    }

    public static void SetMusicVolume(float value)
    {
        if (Instance != null)
        {
            Instance.musicVolume = value;
            Instance.musicSource.volume = value;
            PlayerPrefs.SetFloat("PA_MUSIC_VOLUME", value);
        }
    }
    
    // Bootstrap removed — now handled by GameCoreBootstrapper
}
