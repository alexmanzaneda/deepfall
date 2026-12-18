using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static UiBuilder;

// Herramienta de EDITOR: menú "Deepfall → Montar base del juego".
// Crea los prefabs SOLO si no existen. Rehace enteras las escenas de menú y créditos (ver MenuBuilder)
// y, en Level01, los objetos "Gameplay", "HUD" y "Environment". El resto de la escena no se toca.
// OJO: lo que se ponga a mano dentro de ellos se pierde al volver a ejecutarlo.
public static class GameBaseBuilder
{
    const string Root = "Assets/_Deepfall";
    const string Materials = Root + "/Materials";
    const string Prefabs = Root + "/Prefabs";
    const string Scenes = Root + "/Scenes";

    static readonly Color Cyan = new Color(0.45f, 1f, 0.95f);
    static readonly Color Orange = new Color(1f, 0.62f, 0.18f);
    static readonly Color Violet = new Color(0.62f, 0.30f, 0.85f);
    static readonly Color Pink = new Color(1f, 0.45f, 0.80f);
    static readonly Color Red = new Color(0.95f, 0.22f, 0.25f);

    // Rehace el juego entero en el orden correcto. Es el único menú que hace falta normalmente.
    [MenuItem("Deepfall/Montar todo", priority = 0)]
    public static void BuildAll()
    {
        Build();                     // prefabs básicos, menú, créditos y nivel
        CombatAudioBuilder.Build();  // bombas, barrel roll y sonido, encima de lo anterior
        LookBuilder.Build();         // brillo y postprocesado: al final, cuando ya existen todos los materiales
    }

    [MenuItem("Deepfall/Montar base del juego")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(Root, "Prefabs");

        var impact = ParticlePrefab("FX_Impact", Cyan, 10, 6f, 0.18f, 0.3f);
        var enemyDeath = ParticlePrefab("FX_EnemyDeath", Pink, 35, 10f, 0.45f, 0.7f);
        ParticlePrefab("FX_ShipExplosion", Orange, 60, 14f, 0.55f, 1f);
        ParticlePrefab("FX_ShipHit", Orange, 26, 13f, 0.3f, 0.6f);
        LaserPrefab(impact);
        DrifterPrefab(enemyDeath);
        EnemyBulletPrefab(impact);
        if (!TryLoad("Boss", out _)) BossBuilder.Build();
        EnemiesItemsBuilder.Build();

        MenuBuilder.Build();
        BuildLevel();

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath(SceneNames.Menu), true),
            new EditorBuildSettingsScene(ScenePath(SceneNames.Level), true),
            new EditorBuildSettingsScene(ScenePath(SceneNames.Credits), true),
        };
        AssetDatabase.SaveAssets();
        Debug.Log("Deepfall: base del juego montada.");
    }

    // ==================== nivel ====================

    static void BuildLevel()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath(SceneNames.Level), OpenSceneMode.Single);

        // Al abrir una escena Unity puede descargar assets: cargamos los prefabs después, no antes.
        TryLoad("LaserBolt", out var bolt);
        TryLoad("FX_ShipExplosion", out var shipDeath);
        TryLoad("FX_ShipHit", out var shipHit);
        TryLoad("Boss", out var bossPrefab);

        var rail = Object.FindAnyObjectByType<RailMover>();
        var ship = Object.FindAnyObjectByType<PlayerShipController>().gameObject;
        var cam = Object.FindAnyObjectByType<Camera>();

        // --- Nave ---
        ship.tag = "Player";
        ship.GetComponent<BoxCollider>().isTrigger = true; // detecta contactos sin rebotar
        var body = GetOrAdd<Rigidbody>(ship);
        body.isKinematic = true;
        body.useGravity = false;

        var health = GetOrAdd<PlayerHealth>(ship);
        health.model = ship.transform.Find("Model").gameObject;
        health.explosionEffect = shipDeath;
        health.hitEffect = shipHit;
        ShipBuilder.Build(ship);
        GetOrAdd<ShipLaser>(ship).boltPrefab = bolt.GetComponent<LaserBolt>();
        GetOrAdd<CameraShake>(cam.gameObject);

        // --- Decorado ---
        LevelBuilder.BuildEnvironment(rail.transform, cam, FindSun());

        // --- Gameplay ---
        DestroyIfExists("Gameplay");
        DestroyIfExists("HUD");
        DestroyIfExists("EventSystem");

        var gameplay = new GameObject("Gameplay");
        var enemies = new GameObject("Enemies");
        enemies.transform.SetParent(gameplay.transform);

        LevelBuilder.PlaceEnemies(enemies.transform);
        CheckpointBuilder.Place(gameplay.transform, LevelBuilder.StartPoints);

        var boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, gameplay.transform);
        boss.transform.position = new Vector3(0f, 1f, LevelBuilder.StartPoints[3] + 32f);

        var manager = new GameObject("GameManager").AddComponent<GameManager>();
        manager.transform.SetParent(gameplay.transform);
        manager.rail = rail;
        manager.player = health;
        manager.boss = boss.GetComponent<Boss>();
        manager.startPoints = (float[])LevelBuilder.StartPoints.Clone();
        manager.hud = BuildHud(health);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // Hay más luces (el faro de la nave, los arcos...): el sol es la única direccional.
    static Light FindSun()
    {
        foreach (var light in Object.FindObjectsByType<Light>())
            if (light.type == LightType.Directional) return light;
        return null;
    }

    static HUD BuildHud(PlayerHealth player)
    {
        var canvas = CreateCanvas("HUD");
        var hud = canvas.gameObject.AddComponent<HUD>();
        hud.player = player;
        var root = canvas.transform;

        // Escudo, vidas y bombas: abajo a la izquierda
        CreateText(root, "ShieldLabel", "SHIELD", 26, TextAnchor.LowerLeft, Vector2.zero, new Vector2(40, 130), new Vector2(300, 36));
        hud.shieldFill = CreateBar(root, "ShieldBar", Cyan, Vector2.zero, new Vector2(40, 96), new Vector2(420, 28));
        hud.livesText = CreateText(root, "Lives", "LIVES  3", 30, TextAnchor.LowerLeft, Vector2.zero, new Vector2(40, 44), new Vector2(200, 40));
        hud.bombsText = CreateText(root, "Bombs", "BOMBS  3", 30, TextAnchor.LowerLeft, Vector2.zero, new Vector2(262, 44), new Vector2(240, 40));

        // Boss: arriba en el centro
        var top = new Vector2(0.5f, 1f);
        var bossPanel = CreateRect(root, "BossPanel", top, new Vector2(0, -30), new Vector2(900, 80));
        CreateText(bossPanel, "Label", "BOSS", 28, TextAnchor.UpperCenter, top, Vector2.zero, new Vector2(400, 36));
        hud.bossFill = CreateBar(bossPanel, "Bar", Red, top, new Vector2(0, -42), new Vector2(900, 24));
        hud.bossPanel = bossPanel.gameObject;

        var center = new Vector2(0.5f, 0.5f);
        hud.messageText = CreateText(root, "Message", "", 64, TextAnchor.MiddleCenter, center, new Vector2(0, 230), new Vector2(1200, 100));

        // Retícula: cuatro trazos alrededor del centro
        hud.reticle = CreateRect(root, "Reticle", center, Vector2.zero, new Vector2(64, 64));
        hud.reticle.pivot = center;
        CreateImage(hud.reticle, "Left", Cyan, center, new Vector2(-24, 0), new Vector2(18, 4));
        CreateImage(hud.reticle, "Right", Cyan, center, new Vector2(24, 0), new Vector2(18, 4));
        CreateImage(hud.reticle, "Top", Cyan, center, new Vector2(0, 24), new Vector2(4, 18));
        CreateImage(hud.reticle, "Bottom", Cyan, center, new Vector2(0, -24), new Vector2(4, 18));

        // Pausa
        var pause = CreateOverlay(root, "PausePanel", "PAUSED", Color.white, Cyan);
        hud.pausePanel = pause.gameObject;
        hud.resumeButton = CreateButton(pause, "Resume", "Resume", new Vector2(0, -20));
        hud.pauseMenuButton = CreateButton(pause, "Menu", "Main menu", new Vector2(0, -125));

        // Derrota
        var over = CreateOverlay(root, "GameOverPanel", "GAME OVER", Orange, Red);
        hud.gameOverPanel = over.gameObject;
        hud.retryButton = CreateButton(over, "Retry", "Try again", new Vector2(0, -20));
        hud.gameOverMenuButton = CreateButton(over, "Menu", "Main menu", new Vector2(0, -125));

        // Victoria: sin fondo, para que se vea la explosión del boss
        var victory = CreateRect(root, "VictoryPanel", center, Vector2.zero, new Vector2(1400, 300));
        CreateTitle(victory, "Title", "VICTORY!", 150, TextAnchor.MiddleCenter, center, new Vector2(0, 50), new Vector2(1600, 180), Cyan, fall: 160f);
        CreateText(victory, "Subtitle", "The abyss is calm once more", 36, TextAnchor.MiddleCenter, center, new Vector2(0, -80), new Vector2(1400, 60));
        hud.victoryPanel = victory.gameObject;

        CreateEventSystem();
        return hud;
    }

    // ==================== prefabs ====================

    static GameObject LaserPrefab(GameObject impact)
    {
        if (TryLoad("LaserBolt", out var existing)) return existing;

        var go = new GameObject("LaserBolt");
        // La cápsula de Unity es vertical: se tumba el hijo visual, no la raíz
        Part(go, PrimitiveType.Capsule, "Visual", Vector3.zero, new Vector3(90, 0, 0), new Vector3(0.3f, 1f, 0.3f), Unlit("Laser", Cyan));
        var col = go.AddComponent<CapsuleCollider>();
        col.isTrigger = true;
        col.direction = 2; // eje Z
        col.radius = 0.2f;
        col.height = 2.4f; // más que los 1,6 que avanza por paso de física: evita el efecto túnel
        Kinematic(go, true);
        go.AddComponent<LaserBolt>().impactEffect = impact;
        return Save(go);
    }

    static GameObject EnemyBulletPrefab(GameObject impact)
    {
        if (TryLoad("EnemyBullet", out var existing)) return existing;

        var go = new GameObject("EnemyBullet");
        Part(go, PrimitiveType.Sphere, "Visual", Vector3.zero, Vector3.zero, Vector3.one * 0.8f, Unlit("EnemyBullet", Red));
        var col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.4f;
        Kinematic(go, true);
        var damage = go.AddComponent<ContactDamage>();
        damage.damage = 15;
        damage.destroyOnHit = true;
        damage.hitEffect = impact;
        go.AddComponent<EnemyBullet>();
        return Save(go);
    }

    static GameObject DrifterPrefab(GameObject death)
    {
        if (TryLoad("EnemyDrifter", out var existing)) return existing;

        var body = Lit("Enemy_Drifter", Violet);
        var glow = Unlit("Enemy_DrifterGlow", Pink);

        var go = new GameObject("EnemyDrifter");
        Part(go, PrimitiveType.Sphere, "Bell", new Vector3(0, 0.3f, 0), Vector3.zero, new Vector3(2.4f, 1.6f, 2.4f), body);
        // La esfera de Unity es lisa; la nuestra es facetada, como el resto del juego
        go.transform.Find("Bell").GetComponent<MeshFilter>().sharedMesh = LowPolyMeshes.Sphere();
        Part(go, PrimitiveType.Sphere, "Core", new Vector3(0, -0.2f, 0), Vector3.zero, Vector3.one * 1.1f, glow);
        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.PI / 3f;
            var pos = new Vector3(Mathf.Cos(angle) * 0.7f, -1.2f, Mathf.Sin(angle) * 0.7f);
            Part(go, PrimitiveType.Capsule, "Tentacle_" + i, pos, Vector3.zero, new Vector3(0.16f, 0.8f, 0.16f), glow);
        }
        go.AddComponent<SphereCollider>().radius = 1.3f;
        Kinematic(go);

        var health = go.AddComponent<Health>();
        health.maxHealth = 4;
        health.deathEffect = death;
        go.AddComponent<HitFlash>();
        go.AddComponent<ContactDamage>().damage = 20;
        go.AddComponent<EnemyDrift>();
        return Save(go);
    }

    // Estallido de cubitos: encaja con el estilo low-poly.
    internal static GameObject ParticlePrefab(string name, Color color, int count, float speed, float size, float life)
    {
        if (TryLoad(name, out var existing)) return existing;

        var go = new GameObject(name);
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particles.main;
        main.duration = life;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.3f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.4f, size);
        main.startRotation3D = true;
        main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy; // se borra solo al terminar

        var emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = size;

        var sizeOverLife = particles.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

        // El agua frena los fragmentos
        var limit = particles.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = speed * 0.2f;
        limit.dampen = 0.12f;

        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = cube.GetComponent<MeshFilter>().sharedMesh;
        renderer.sharedMaterial = Unlit(name, color);
        Object.DestroyImmediate(cube);
        return Save(go);
    }

    internal static void Kinematic(GameObject go, bool smooth = false)
    {
        var body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        // La física va a 50 pasos por segundo: interpolar evita que los proyectiles se vean a saltos
        if (smooth) body.interpolation = RigidbodyInterpolation.Interpolate;
    }

    internal static void Part(GameObject parent, PrimitiveType type, string name, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        Object.DestroyImmediate(go.GetComponent<Collider>()); // el collider lo lleva la raíz
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
    }

    internal static bool TryLoad(string name, out GameObject prefab)
    {
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + name + ".prefab");
        return prefab != null;
    }

    internal static GameObject Save(GameObject go)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, Prefabs + "/" + go.name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    static Material Lit(string name, Color color) => GetMaterial(name, color, "Universal Render Pipeline/Lit");
    internal static Material Unlit(string name, Color color) => GetMaterial(name, color, "Universal Render Pipeline/Unlit");

    internal static Material GetMaterial(string name, Color color, string shader)
    {
        string path = Materials + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        mat = new Material(Shader.Find(shader));
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.2f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // ==================== utilidades ====================

    internal static string ScenePath(string name) => Scenes + "/" + name + ".unity";

    internal static T GetOrAdd<T>(GameObject go) where T : Component =>
        go.TryGetComponent<T>(out var existing) ? existing : go.AddComponent<T>();

    static void DestroyIfExists(string name)
    {
        var go = GameObject.Find(name);
        if (go != null) Object.DestroyImmediate(go);
    }

    internal static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child))
            AssetDatabase.CreateFolder(parent, child);
    }
}
