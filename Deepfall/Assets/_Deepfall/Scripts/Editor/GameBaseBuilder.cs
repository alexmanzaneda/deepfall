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

        BuildControlPanel(root, hud);
        BuildDepthPlate(root, hud);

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
        hud.victoryHitsText = CreateText(victory, "Hits", "", 36, TextAnchor.MiddleCenter, center, new Vector2(0, -140), new Vector2(1400, 60), Orange);
        hud.victoryPanel = victory.gameObject;

        CreateEventSystem();
        return hud;
    }

    // ==================== instrumentos del HUD ====================
    // Todo se mide desde la esquina inferior izquierda de cada placa (ancla (0, 0)), en píxeles
    // de una pantalla de 1920×1080. Las medidas salen de Pad, el margen interior: así ningún
    // instrumento toca el marco, y entre dos instrumentos hay Pad, una línea de latón y otra vez Pad.

    const float Pad = 22f;
    const int LabelSize = 22;
    const float LabelHeight = 28f;
    static readonly Color Brass = new Color(0.86f, 0.64f, 0.30f);
    static readonly Color PlateColor = new Color(0.01f, 0.06f, 0.09f, 0.93f);
    static readonly Color PlateBase = new Color(0.02f, 0.08f, 0.11f); // la placa vista sobre el agua, opaca
    static readonly Color LabelColor = new Color(1f, 0.88f, 0.62f);

    // Abajo a la izquierda: escudo en arco con su porcentaje, pilotos de vida y bombas.
    static void BuildControlPanel(Transform root, HUD hud)
    {
        // Escudo. El arco está abierto por abajo (sus puntas quedan a media altura del radio por
        // debajo del centro) y en ese hueco va la etiqueta, con 4 px de aire.
        const float gaugeSize = 150f, radius = gaugeSize * 0.5f;
        float cx = Pad + radius;
        float cy = Pad + LabelHeight + 4f + radius * 0.5f;
        float top = cy + radius;                               // parte más alta del arco
        float gaugeRight = Pad + gaugeSize;

        // La columna de la derecha empieza tras el separador; sus valores, en una segunda columna
        float divider = gaugeRight + Pad;
        float column = divider + Pad;
        float values = column + 114f;
        const float light = 26f, lightGap = 8f, bombsWidth = 72f;
        float right = Mathf.Max(values + 3 * light + 2 * lightGap, values + bombsWidth);
        var size = new Vector2(right + Pad, top + Pad);

        var panel = CreatePlate(root, "ControlPanel", Vector2.zero, new Vector2(32, 32), size).transform;

        var gauge = CreateRect(panel, "ShieldGauge", Vector2.zero, new Vector2(cx - radius, cy - radius), new Vector2(gaugeSize, gaugeSize))
            .gameObject.AddComponent<ArcGauge>();
        gauge.thickness = 15f;
        gauge.steps = 24;
        gauge.color = Cyan;
        gauge.backColor = PlateBase;
        gauge.raycastTarget = false;
        hud.shieldGauge = gauge;
        hud.shieldDigits = CreateDigits(panel, "ShieldDigits", 3, Cyan, new Vector2(cx - 36, cy - 20), new Vector2(72, 40), false);
        CreateLabel(panel, "ShieldLabel", "SHIELD", new Vector2(cx - 60, Pad), new Vector2(120, LabelHeight), TextAnchor.MiddleCenter);

        Divider(panel, divider, size.y);

        // Dos filas repartidas en la altura útil: vidas arriba, bombas abajo
        float usable = size.y - 2 * Pad;
        float livesY = Pad + usable * 0.75f, bombsY = Pad + usable * 0.25f;

        // Vidas: tres pilotos con forma de rombo (un panel con el corte de esquina al máximo)
        CreateLabel(panel, "LivesLabel", "LIVES", new Vector2(column, livesY - LabelHeight * 0.5f), new Vector2(110, LabelHeight), TextAnchor.MiddleLeft);
        hud.lifeLights = new UnityEngine.UI.Graphic[GameSession.StartLives];
        for (int i = 0; i < hud.lifeLights.Length; i++)
        {
            var pos = new Vector2(values + i * (light + lightGap), livesY - light * 0.5f);
            hud.lifeLights[i] = CreatePanel(panel, "Life" + (i + 1), Orange, light * 0.5f, 0f, Vector2.zero, pos, new Vector2(light, light));
        }

        // Bombas: número de dos dígitos, porque recogiendo ítems pueden pasar de las iniciales
        const float bombsHeight = 56f;
        CreateLabel(panel, "BombsLabel", "BOMBS", new Vector2(column, bombsY - LabelHeight * 0.5f), new Vector2(110, LabelHeight), TextAnchor.MiddleLeft);
        hud.bombsDisplay = CreateDigits(panel, "BombsDigits", 2, Orange, new Vector2(values, bombsY - bombsHeight * 0.5f), new Vector2(bombsWidth, bombsHeight), true);
    }

    // Arriba a la izquierda: profundidad y enemigos abatidos. Cada uno, etiqueta encima y número debajo.
    static void BuildDepthPlate(Transform root, HUD hud)
    {
        const float digitsHeight = 44f, depthWidth = 124f, hitsWidth = 94f, unitWidth = 26f;
        float labelY = Pad + digitsHeight + 6f;
        float divider = Pad + depthWidth + 6f + unitWidth + Pad;
        float hitsX = divider + Pad;
        var size = new Vector2(hitsX + hitsWidth + Pad, labelY + LabelHeight + Pad - 6f);

        var plate = CreatePlate(root, "DepthPlate", new Vector2(0f, 1f), new Vector2(32, -32), size).transform;

        CreateLabel(plate, "DepthLabel", "DEPTH", new Vector2(Pad, labelY), new Vector2(110, LabelHeight), TextAnchor.MiddleLeft);
        hud.depthDisplay = CreateDigits(plate, "DepthDigits", 4, Cyan, new Vector2(Pad, Pad), new Vector2(depthWidth, digitsHeight), false);
        CreateText(plate, "DepthUnit", "m", 26, TextAnchor.LowerLeft, Vector2.zero, new Vector2(Pad + depthWidth + 6f, Pad - 4f), new Vector2(unitWidth, 34), Cyan);

        Divider(plate, divider, size.y);

        CreateLabel(plate, "HitsLabel", "HITS", new Vector2(hitsX, labelY), new Vector2(110, LabelHeight), TextAnchor.MiddleLeft);
        hud.hitsDisplay = CreateDigits(plate, "HitsDigits", 3, Orange, new Vector2(hitsX, Pad), new Vector2(hitsWidth, digitsHeight), false);
    }

    // Placa de fondo con borde de latón y cuatro remaches en las esquinas. El corte de las esquinas
    // es pequeño para que los remaches no queden pegados a la diagonal.
    static BevelPanel CreatePlate(Transform root, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var plate = CreatePanel(root, name, PlateColor, 14f, 3f, anchor, pos, size);
        plate.borderColor = Brass;
        const float inset = 11f, rivet = 6f;
        Vector2[] corners =
        {
            new Vector2(inset, inset), new Vector2(size.x - inset - rivet, inset),
            new Vector2(inset, size.y - inset - rivet), new Vector2(size.x - inset - rivet, size.y - inset - rivet),
        };
        for (int i = 0; i < corners.Length; i++)
            CreatePanel(plate.transform, "Rivet" + (i + 1), Brass, 3f, 0f, Vector2.zero, corners[i], new Vector2(rivet, rivet));
        return plate;
    }

    // Línea vertical de latón que separa dos instrumentos de una placa.
    static void Divider(Transform plate, float x, float height) =>
        CreateImage(plate, "Divider", new Color(Brass.r, Brass.g, Brass.b, 0.45f), Vector2.zero,
            new Vector2(x, Pad), new Vector2(2f, height - 2f * Pad));

    static void CreateLabel(Transform parent, string name, string text, Vector2 pos, Vector2 size, TextAnchor align) =>
        CreateText(parent, name, text, LabelSize, align, Vector2.zero, pos, size, LabelColor);

    // Display de siete segmentos. Los segmentos apagados son del mismo color, muy oscurecido.
    static SegmentDisplay CreateDigits(Transform parent, string name, int digits, Color color, Vector2 pos, Vector2 size, bool leadingZeros)
    {
        var display = CreateRect(parent, name, Vector2.zero, pos, size).gameObject.AddComponent<SegmentDisplay>();
        display.digits = digits;
        display.leadingZeros = leadingZeros;
        display.color = color;
        display.backColor = PlateBase;
        display.raycastTarget = false;
        return display;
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
