using UnityEngine;

/// <summary>
/// Central bootstrapper for all core managers in Pixel Abyss.
/// Creates a single "GameCore" parent GameObject with all global managers as children.
/// This replaces 11+ individual [RuntimeInitializeOnLoadMethod] scattered across the codebase.
/// 
/// Managers that remain self-bootstrapping (scene-specific):
///   - StoryVisualEffects (attaches to Camera.main)
///   - SettingsUI (Settings scene only)
///   - LevelExpBarUI (gameplay scenes only)
///   - SkillTreeUI (gameplay scenes only)
///   - GameHUD (all scenes)
///   - DebugMenu (debug builds only)
///   - DeveloperRoomSceneBootstrap (DeveloperRoom scene only)
/// </summary>
public static class GameCoreBootstrapper
{
    private static bool isInitialized = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (isInitialized) return;
        isInitialized = true;

        // === PHASE 1: Static systems (no GameObject needed) ===
        GameDataManager.EnsureLoaded();

        // === PHASE 2: Create the GameCore parent ===
        GameObject core = new GameObject("GameCore");
        Object.DontDestroyOnLoad(core);

        // === PHASE 3: Core infrastructure (order matters!) ===
        // These must init first because other managers depend on them.
        CreateChild<SceneTransitionEffect>(core, "SceneTransitionEffect");
        CreateChild<GameFeelManager>(core, "GameFeelManager");
        CreateChild<ParticleEffectsManager>(core, "ParticleEffectsManager");
        CreateChild<AudioManager>(core, "AudioManager");
        CreateChild<MusicController>(core, "MusicController");
        CreateChild<CheckpointSystem>(core, "CheckpointSystem");

        // === PHASE 4: Story & narrative systems ===
        CreateChild<StoryManager>(core, "StoryManager");
        CreateChild<DialogueManager>(core, "DialogueManager");
        CreateChild<MetaNarrativeManager>(core, "MetaNarrativeManager");
        CreateChild<EndingManager>(core, "EndingManager");
        CreateChild<AchievementSystem>(core, "AchievementSystem");

        // === PHASE 5: Global status effects (moved from Player) ===
        CreateChild<StatusEffectManager>(core, "StatusEffectManager");

        Debug.Log("[GameCore] All core managers initialized under single GameCore object.");
    }

    private static T CreateChild<T>(GameObject parent, string name) where T : Component
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(parent.transform);
        return child.AddComponent<T>();
    }
}
