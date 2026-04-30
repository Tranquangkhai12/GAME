using UnityEngine;

/// <summary>
/// Code-based particle effects for Pixel Abyss.
/// All effects are created at runtime — no external assets needed.
/// </summary>
public class ParticleEffectsManager : MonoBehaviour
{
    public static ParticleEffectsManager Instance { get; private set; }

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
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // === Static convenience methods ===

    public static void SpawnHitEffect(Vector3 position)
    {
        if (Instance != null) Instance.CreateHitParticles(position);
    }

    public static void SpawnDeathEffect(Vector3 position)
    {
        if (Instance != null) Instance.CreateDeathParticles(position);
    }

    public static void SpawnDashEffect(Vector3 position, bool facingRight)
    {
        if (Instance != null) Instance.CreateDashParticles(position, facingRight);
    }

    public static void SpawnCollectEffect(Vector3 position)
    {
        if (Instance != null) Instance.CreateCollectParticles(position);
    }

    public static void SpawnCheckpointEffect(Vector3 position)
    {
        if (Instance != null) Instance.CreateCheckpointParticles(position);
    }

    public static void SpawnHealEffect(Vector3 position)
    {
        if (Instance != null) Instance.CreateHealParticles(position);
    }

    // === Particle system creators ===

    private void CreateHitParticles(Vector3 pos)
    {
        GameObject go = new GameObject("HitVFX");
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.3f;
        main.startSpeed = 5f;
        main.startSize = 0.15f;
        main.maxParticles = 15;
        main.startColor = new Color(1f, 0.8f, 0.3f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 0.2f;
        main.loop = false;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] {
            new ParticleSystem.Burst(0f, 10)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.2f;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetParticleMaterial();

        ps.Play();
        Destroy(go, 1f);
    }

    private void CreateDeathParticles(Vector3 pos)
    {
        GameObject go = new GameObject("DeathVFX");
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 1f;
        main.startSpeed = 3f;
        main.startSize = 0.2f;
        main.maxParticles = 30;
        main.startColor = new Color(0.8f, 0.1f, 0.1f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 0.5f;
        main.loop = false;
        main.gravityModifier = 1f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] {
            new ParticleSystem.Burst(0f, 25)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.5f;

        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetParticleMaterial();

        ps.Play();
        Destroy(go, 2f);
    }

    private void CreateDashParticles(Vector3 pos, bool facingRight)
    {
        GameObject go = new GameObject("DashVFX");
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.3f;
        main.startSpeed = 2f;
        main.startSize = 0.1f;
        main.maxParticles = 10;
        main.startColor = new Color(0.6f, 0.8f, 1f, 0.7f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 0.2f;
        main.loop = false;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] {
            new ParticleSystem.Burst(0f, 8)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 15f;
        shape.radius = 0.1f;
        shape.rotation = new Vector3(0f, 0f, facingRight ? 180f : 0f);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetParticleMaterial();

        ps.Play();
        Destroy(go, 1f);
    }

    private void CreateCollectParticles(Vector3 pos)
    {
        GameObject go = new GameObject("CollectVFX");
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.5f;
        main.startSpeed = 2f;
        main.startSize = 0.12f;
        main.maxParticles = 12;
        main.startColor = new Color(1f, 0.9f, 0.3f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 0.3f;
        main.loop = false;
        main.gravityModifier = -0.5f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] {
            new ParticleSystem.Burst(0f, 10)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.3f;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetParticleMaterial();

        ps.Play();
        Destroy(go, 1.5f);
    }

    private void CreateCheckpointParticles(Vector3 pos)
    {
        GameObject go = new GameObject("CheckpointVFX");
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 1f;
        main.startSpeed = 1.5f;
        main.startSize = 0.1f;
        main.maxParticles = 20;
        main.startColor = new Color(0f, 1f, 0.5f, 0.8f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 0.5f;
        main.loop = false;
        main.gravityModifier = -0.3f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] {
            new ParticleSystem.Burst(0f, 15)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.5f;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetParticleMaterial();

        ps.Play();
        Destroy(go, 2f);
    }

    private void CreateHealParticles(Vector3 pos)
    {
        GameObject go = new GameObject("HealVFX");
        go.transform.position = pos;

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.8f;
        main.startSpeed = 1f;
        main.startSize = 0.1f;
        main.maxParticles = 15;
        main.startColor = new Color(0.3f, 1f, 0.5f, 0.8f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.duration = 0.5f;
        main.loop = false;
        main.gravityModifier = -1f;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[] {
            new ParticleSystem.Burst(0f, 12)
        });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.3f;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetParticleMaterial();

        ps.Play();
        Destroy(go, 1.5f);
    }

    // Shared particle material
    private static Material _particleMat;
    private Material GetParticleMaterial()
    {
        if (_particleMat == null)
        {
            Shader shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null || shader.name == "Hidden/InternalErrorShader")
            {
                shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            }
            if (shader == null || shader.name == "Hidden/InternalErrorShader")
            {
                shader = Shader.Find("Sprites/Default");
            }

            if (shader != null)
            {
                _particleMat = new Material(shader);
                _particleMat.SetFloat("_Surface", 1f); // Transparent
                _particleMat.SetInt("_Blend", 0); // Alpha
            }
        }
        return _particleMat;
    }
}
