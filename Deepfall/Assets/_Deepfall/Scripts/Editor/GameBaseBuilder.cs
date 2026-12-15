using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Herramienta de EDITOR: menú "Deepfall → Montar base del juego".
// Crea los prefabs y las escenas de menú y créditos SOLO si no existen, y rehace en Level01
// los objetos "Gameplay" y "HUD". El resto de la escena no se toca.
// OJO: lo que se ponga a mano dentro de "Gameplay" o "HUD" se pierde al volver a ejecutarlo.
public static class GameBaseBuilder
{
    const string Root = "Assets/_Deepfall";
    const string Materials = Root + "/Materials";
    const string Prefabs = Root + "/Prefabs";
    const string Scenes = Root + "/Scenes";

    internal const string ControlsHelp =
        "WASD mover   ·   Ratón apuntar   ·   Clic izquierdo láser   ·   Clic derecho bomba   ·   Espacio barrel roll   ·   Esc pausa";

    static readonly float[] StartPoints = { 0f, 320f, 640f, 950f };

    static readonly Color Water = new Color(0.02f, 0.16f, 0.24f);
    static readonly Color Cyan = new Color(0.45f, 1f, 0.95f);
    static readonly Color Orange = new Color(1f, 0.62f, 0.18f);
    static readonly Color Violet = new Color(0.62f, 0.30f, 0.85f);
    static readonly Color Pink = new Color(1f, 0.45f, 0.80f);
    static readonly Color Red = new Color(0.95f, 0.22f, 0.25f);
    static readonly Color PanelColor = new Color(0.01f, 0.07f, 0.11f, 0.85f);

    [MenuItem("Deepfall/Montar base del juego")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        EnsureFolder(Root, "Prefabs");

        var impact = ParticlePrefab("FX_Impact", Cyan, 10, 6f, 0.18f, 0.3f);
        var enemyDeath = ParticlePrefab("FX_EnemyDeath", Pink, 35, 10f, 0.45f, 0.7f);
        var shipDeath = ParticlePrefab("FX_ShipExplosion", Orange, 60, 14f, 0.55f, 1f);
        LaserPrefab(impact);
        DrifterPrefab(enemyDeath);
        BossPrefab(EnemyBulletPrefab(impact), shipDeath);

        BuildMenu();
        BuildCredits();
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
        TryLoad("EnemyDrifter", out var drifter);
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
        GetOrAdd<ShipLaser>(ship).boltPrefab = bolt.GetComponent<LaserBolt>();
        GetOrAdd<CameraShake>(cam.gameObject);

        // --- Decorado: chocar con una roca hace daño ---
        GetOrAdd<ContactDamage>(GameObject.Find("Seabed/Rocks")).damage = 25;

        // --- Gameplay ---
        DestroyIfExists("Gameplay");
        DestroyIfExists("HUD");
        DestroyIfExists("EventSystem");

        var gameplay = new GameObject("Gameplay");
        var enemies = new GameObject("Enemies");
        enemies.transform.SetParent(gameplay.transform);

        // Colocación provisional, siempre igual. Se deja un hueco tras cada punto de inicio.
        int index = 0;
        for (float z = 60f; z < 900f; z += 22f, index++)
        {
            if (NearStartPoint(z)) continue;
            var enemy = (GameObject)PrefabUtility.InstantiatePrefab(drifter, enemies.transform);
            enemy.transform.position = new Vector3(Mathf.Sin(index * 2.1f) * 6f, Mathf.Cos(index * 1.3f) * 3f, z);
        }

        var boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab, gameplay.transform);
        boss.transform.position = new Vector3(0f, 1f, StartPoints[3] + 32f);

        var manager = new GameObject("GameManager").AddComponent<GameManager>();
        manager.transform.SetParent(gameplay.transform);
        manager.rail = rail;
        manager.player = health;
        manager.boss = boss.GetComponent<Boss>();
        manager.startPoints = (float[])StartPoints.Clone();
        manager.hud = BuildHud(health);

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static bool NearStartPoint(float z)
    {
        foreach (float start in StartPoints)
            if (z > start - 5f && z < start + 45f) return true;
        return false;
    }

    static HUD BuildHud(PlayerHealth player)
    {
        var canvas = CreateCanvas("HUD");
        var hud = canvas.gameObject.AddComponent<HUD>();
        hud.player = player;
        var root = canvas.transform;

        // Escudo, vidas y bombas: abajo a la izquierda
        CreateText(root, "ShieldLabel", "ESCUDO", 26, TextAnchor.LowerLeft, Vector2.zero, new Vector2(40, 130), new Vector2(300, 36));
        hud.shieldFill = CreateBar(root, "ShieldBar", Cyan, Vector2.zero, new Vector2(40, 96), new Vector2(420, 28));
        hud.livesText = CreateText(root, "Lives", "VIDAS  3", 30, TextAnchor.LowerLeft, Vector2.zero, new Vector2(40, 44), new Vector2(200, 40));
        hud.bombsText = CreateText(root, "Bombs", "BOMBAS  3", 30, TextAnchor.LowerLeft, Vector2.zero, new Vector2(250, 44), new Vector2(240, 40));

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
        var pause = CreateOverlay(root, "PausePanel", "PAUSA", Color.white);
        hud.pausePanel = pause.gameObject;
        hud.resumeButton = CreateButton(pause, "Resume", "Continuar", new Vector2(0, -20));
        hud.pauseMenuButton = CreateButton(pause, "Menu", "Menú principal", new Vector2(0, -120));

        // Derrota
        var over = CreateOverlay(root, "GameOverPanel", "GAME OVER", Red);
        hud.gameOverPanel = over.gameObject;
        hud.retryButton = CreateButton(over, "Retry", "Volver a intentarlo", new Vector2(0, -20));
        hud.gameOverMenuButton = CreateButton(over, "Menu", "Menú principal", new Vector2(0, -120));

        // Victoria: sin fondo, para que se vea la explosión del boss
        var victory = CreateRect(root, "VictoryPanel", center, Vector2.zero, new Vector2(1400, 300));
        CreateText(victory, "Title", "¡VICTORIA!", 110, TextAnchor.MiddleCenter, center, new Vector2(0, 40), new Vector2(1400, 140), Cyan);
        CreateText(victory, "Subtitle", "El abismo vuelve a estar en calma", 36, TextAnchor.MiddleCenter, center, new Vector2(0, -60), new Vector2(1400, 60));
        hud.victoryPanel = victory.gameObject;

        CreateEventSystem();
        return hud;
    }

    // ==================== menú y créditos ====================

    static void BuildMenu()
    {
        if (SceneExists(SceneNames.Menu)) return;
        var scene = NewUiScene(out var root);
        var center = new Vector2(0.5f, 0.5f);

        CreateText(root, "Title", "DEEPFALL", 150, TextAnchor.MiddleCenter, center, new Vector2(0, 270), new Vector2(1600, 190), Cyan);
        CreateText(root, "Subtitle", "Desciende. Dispara. Sobrevive.", 38, TextAnchor.MiddleCenter, center, new Vector2(0, 150), new Vector2(1600, 60));

        var menu = root.gameObject.AddComponent<MainMenu>();
        menu.playButton = CreateButton(root, "Play", "Jugar", new Vector2(0, 10));
        menu.creditsButton = CreateButton(root, "Credits", "Créditos", new Vector2(0, -90));
        menu.quitButton = CreateButton(root, "Quit", "Salir", new Vector2(0, -190));

        CreateText(root, "Help",
            ControlsHelp,
            28, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(1800, 50));

        EditorSceneManager.SaveScene(scene, ScenePath(SceneNames.Menu));
    }

    static void BuildCredits()
    {
        if (SceneExists(SceneNames.Credits)) return;
        var scene = NewUiScene(out var root);
        var center = new Vector2(0.5f, 0.5f);

        CreateText(root, "Title", "CRÉDITOS", 100, TextAnchor.MiddleCenter, center, new Vector2(0, 330), new Vector2(1600, 130), Cyan);
        CreateText(root, "Body",
            "Álex Manzaneda\n(nombre de la compañera)\n\n" +
            "Videojocs · Facultat d'Informàtica de Barcelona · UPC\nCurso 2026/27",
            38, TextAnchor.MiddleCenter, center, new Vector2(0, 40), new Vector2(1600, 400));
        root.gameObject.AddComponent<CreditsScreen>().menuButton =
            CreateButton(root, "Menu", "Menú principal", new Vector2(0, -330));

        EditorSceneManager.SaveScene(scene, ScenePath(SceneNames.Credits));
    }

    static UnityEngine.SceneManagement.Scene NewUiScene(out Transform canvas)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cam = Object.FindAnyObjectByType<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Water;
        canvas = CreateCanvas("Canvas").transform;
        CreateEventSystem();
        return scene;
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
        health.maxHealth = 3;
        health.deathEffect = death;
        go.AddComponent<HitFlash>();
        go.AddComponent<ContactDamage>().damage = 20;
        go.AddComponent<EnemyDrift>();
        return Save(go);
    }

    static GameObject BossPrefab(GameObject bullet, GameObject death)
    {
        if (TryLoad("Boss", out var existing)) return existing;

        var body = Lit("Boss_Body", new Color(0.35f, 0.08f, 0.18f));
        var eye = Unlit("Boss_Eye", Orange);

        var go = new GameObject("Boss");
        Part(go, PrimitiveType.Sphere, "Body", Vector3.zero, Vector3.zero, Vector3.one * 6f, body);
        Part(go, PrimitiveType.Sphere, "Eye", new Vector3(0, 0.4f, -2.6f), Vector3.zero, Vector3.one * 1.8f, eye);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            Vector3 dir = Quaternion.Euler(0, 0, angle) * Vector3.up;
            Part(go, PrimitiveType.Cube, "Spike_" + i, dir * 3.4f, new Vector3(0, 0, angle), new Vector3(0.6f, 2.2f, 0.6f), body);
        }
        go.AddComponent<SphereCollider>().radius = 3.2f;
        Kinematic(go);

        var health = go.AddComponent<Health>();
        health.maxHealth = 80;
        health.deathEffect = death;
        go.AddComponent<HitFlash>();
        go.AddComponent<ContactDamage>().damage = 40;
        go.AddComponent<Boss>().bulletPrefab = bullet.GetComponent<EnemyBullet>();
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

    // ==================== interfaz ====================

    static Canvas CreateCanvas(string name)
    {
        var go = new GameObject(name);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; // se adapta a la resolución
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    static void CreateEventSystem()
    {
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>(); // al arrancar usa sus acciones por defecto
    }

    // El ancla también es el pivote: las posiciones se miden desde esa esquina de la pantalla.
    static RectTransform CreateRect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        return rect;
    }

    static Image CreateImage(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var image = CreateRect(parent, name, anchor, pos, size).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    static Text CreateText(Transform parent, string name, string content, int size, TextAnchor align,
        Vector2 anchor, Vector2 pos, Vector2 area, Color? color = null)
    {
        var text = CreateRect(parent, name, anchor, pos, area).gameObject.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text = content;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = align;
        text.color = color ?? Color.white;
        text.raycastTarget = false;
        return text;
    }

    static RectTransform CreateBar(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var back = CreateImage(parent, name, PanelColor, anchor, pos, size);
        var fill = CreateImage(back.transform, "Fill", color, Vector2.zero, Vector2.zero, Vector2.zero).rectTransform;
        Stretch(fill);
        return fill;
    }

    static Transform CreateOverlay(Transform parent, string name, string title, Color titleColor)
    {
        var panel = CreateImage(parent, name, PanelColor, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(panel.rectTransform);
        CreateText(panel.transform, "Title", title, 110, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, 160), new Vector2(1400, 140), titleColor);
        return panel.transform;
    }

    static Button CreateButton(Transform parent, string name, string label, Vector2 pos)
    {
        var center = new Vector2(0.5f, 0.5f);
        var image = CreateImage(parent, name, Color.white, center, pos, new Vector2(460, 80));
        image.raycastTarget = true;

        var button = image.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.normalColor = colors.selectedColor = new Color(0.05f, 0.30f, 0.40f);
        colors.highlightedColor = new Color(0.10f, 0.55f, 0.65f);
        colors.pressedColor = Cyan;
        button.colors = colors;

        CreateText(image.transform, "Label", label, 36, TextAnchor.MiddleCenter, center, Vector2.zero, new Vector2(460, 80));
        return button;
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    // ==================== utilidades ====================

    internal static string ScenePath(string name) => Scenes + "/" + name + ".unity";

    static bool SceneExists(string name) => AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath(name)) != null;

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
