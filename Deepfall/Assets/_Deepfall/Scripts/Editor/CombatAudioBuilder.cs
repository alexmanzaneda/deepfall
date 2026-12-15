using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Herramienta de EDITOR: menú "Deepfall → Montar bombas, barrel roll y sonido".
// Rellena el banco de sonidos, crea los prefabs de la bomba si no existen, y añade a las escenas
// los componentes que falten. Se puede ejecutar todas las veces que haga falta: no duplica nada.
// Hay que ejecutarlo DESPUÉS de "Montar base del juego", porque ese rehace el HUD y sus botones.
public static class CombatAudioBuilder
{
    const string BankFolder = "Assets/_Deepfall/Resources";
    const string BankPath = BankFolder + "/SoundBank.asset";

    static readonly Color Bubble = new Color(0.75f, 0.95f, 1f);
    static readonly Color Wave = new Color(0.35f, 0.95f, 1f, 0.45f);
    static readonly Color Core = new Color(1f, 0.85f, 0.45f, 0.9f);

    [MenuItem("Deepfall/Montar bombas, barrel roll y sonido")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        FillSoundBank();
        ExplosionPrefab();
        BombPrefab();
        AssignPrefabSounds();

        BuildScene(SceneNames.Menu);
        BuildScene(SceneNames.Credits);
        BuildScene(SceneNames.Level);
        AssetDatabase.SaveAssets();
        Debug.Log("Deepfall: bombas, barrel roll y sonido montados.");
    }

    // ==================== sonido ====================

    // Recorre los campos de SoundBank y asigna a cada uno el WAV que se llama igual.
    // Añadir un sonido nuevo es añadir el campo y el fichero: aquí no hay que tocar nada.
    static void FillSoundBank()
    {
        GameBaseBuilder.EnsureFolder("Assets/_Deepfall", "Resources");
        var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
        if (bank == null)
        {
            bank = ScriptableObject.CreateInstance<SoundBank>();
            AssetDatabase.CreateAsset(bank, BankPath);
        }

        foreach (var field in typeof(SoundBank).GetFields())
        {
            if (field.FieldType != typeof(AudioClip)) continue;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxRecipes.Folder + "/" + field.Name + ".wav");
            if (clip != null) field.SetValue(bank, clip);
            else if (field.GetValue(bank) as AudioClip == null)
                Debug.LogWarning("Deepfall: falta el sonido " + field.Name + ".wav");
        }
        EditorUtility.SetDirty(bank);
    }

    // Prefabs que guardan sus propios clips: en qué campo va cada sonido.
    // Se buscan por nombre, así que si un prefab o un campo no existe simplemente se salta.
    static readonly (string prefab, string field, string sound)[] PrefabSounds =
    {
        ("EnemyTurret", "shotSound", "enemyShoot"),
        ("EnemyCharger", "warningSound", "enemyRam"),
        ("EnemyCharger", "chargeSound", "enemyCharge"),
        ("ObstacleTentacle", "riseSound", "obstacle"),
        ("ObstacleVent", "warningSound", "obstacle"),
        ("ObstacleVent", "eruptionSound", "ventEruption"),
        ("ItemSupplyRing", "pickupSound", "pickupShield"),
        ("ItemLaserUpgrade", "pickupSound", "pickupLaser"),
        ("ItemExtraBomb", "pickupSound", "pickupBomb"),

        // coreHitClip se deja vacío: al herir el núcleo ya suena enemyHurt desde Health
        ("Boss", "deathSound", "bossDeath"),
        ("Boss", "roarClip", "bossRoar"),
        ("Boss", "warningClip", "bossAttack"),
        ("Boss", "shootClip", "enemyShoot"),
        ("Boss", "chargeClip", "enemyCharge"),
        ("Boss", "armorHitClip", "bossArmor"),
        ("Boss", "plateBreakClip", "bossPhase"),
        ("Boss", "segmentExplosionClip", "enemyDeath"),
        ("Boss", "headExplosionClip", "shipExplosion"),
    };

    static void AssignPrefabSounds()
    {
        foreach (var (prefabName, field, sound) in PrefabSounds)
        {
            if (!GameBaseBuilder.TryLoad(prefabName, out var prefab)) continue;
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(SfxRecipes.Folder + "/" + sound + ".wav");

            foreach (var script in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                // SerializedObject lee los campos por su nombre, igual que hace el Inspector.
                var data = new SerializedObject(script);
                var property = data.FindProperty(field);
                // Solo se rellena lo vacío: si alguien ha elegido otro clip a mano, se respeta.
                if (property == null || property.objectReferenceValue != null) continue;
                property.objectReferenceValue = clip;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(prefab);
            }
            AssetDatabase.SaveAssetIfDirty(prefab);
        }
    }

    // ==================== prefabs ====================

    static void BombPrefab()
    {
        if (GameBaseBuilder.TryLoad("Bomb", out _)) return;
        GameBaseBuilder.TryLoad("FX_BombExplosion", out var explosion);
        GameBaseBuilder.TryLoad("FX_Impact", out var impact);

        var shell = GameBaseBuilder.GetMaterial("Bomb_Shell", new Color(0.12f, 0.2f, 0.28f), "Universal Render Pipeline/Lit");
        var glow = GameBaseBuilder.Unlit("Bomb_Glow", new Color(1f, 0.75f, 0.25f));

        // Dos anillos luminosos alrededor de una esfera: se distingue del láser, que es alargado
        var go = new GameObject("Bomb");
        GameBaseBuilder.Part(go, PrimitiveType.Sphere, "Shell", Vector3.zero, Vector3.zero, Vector3.one * 0.9f, shell);
        GameBaseBuilder.Part(go, PrimitiveType.Cylinder, "RingA", Vector3.zero, Vector3.zero, new Vector3(1f, 0.07f, 1f), glow);
        GameBaseBuilder.Part(go, PrimitiveType.Cylinder, "RingB", Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(1f, 0.07f, 1f), glow);

        var col = go.AddComponent<SphereCollider>();
        col.isTrigger = true;
        col.radius = 0.6f; // 1,2 de diámetro, más que los 0,9 que avanza por paso: sin efecto túnel
        GameBaseBuilder.Kinematic(go, true);

        var trail = Bubbles(go.transform, "Trail", Vector3.zero, 40f, 0.3f, 0.7f);
        var main = trail.main;
        main.loop = true;
        main.playOnAwake = true;

        var bomb = go.AddComponent<Bomb>();
        bomb.explosionEffect = explosion;
        bomb.bulletEffect = impact;
        GameBaseBuilder.Save(go);
    }

    // La raíz se escala con el radio de la bomba: dentro, 1 unidad = el radio de la explosión.
    static void ExplosionPrefab()
    {
        if (GameBaseBuilder.TryLoad("FX_BombExplosion", out _)) return;
        var sparks = GameBaseBuilder.ParticlePrefab("FX_BombSparks", new Color(1f, 0.7f, 0.25f), 70, 26f, 0.7f, 1.1f);

        var go = new GameObject("FX_BombExplosion");
        var wave = Sphere(go, "Wave", Glow("FX_BombWave", Wave), 1f, 0.55f);
        Sphere(go, "Core", Glow("FX_BombCore", Core), 0.45f, 0.35f);

        var light = new GameObject("Flash").AddComponent<Light>();
        light.transform.SetParent(go.transform, false);
        light.type = LightType.Point;
        light.color = new Color(0.6f, 0.95f, 1f);
        light.intensity = 250f;
        light.range = 35f;
        wave.flash = light;

        PrefabUtility.InstantiatePrefab(sparks, go.transform);

        var bubbles = Bubbles(go.transform, "Bubbles", Vector3.zero, 0f, 0.6f, 1.8f);
        var main = bubbles.main;
        main.playOnAwake = true;
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 12f);
        var emission = bubbles.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 45) });
        GameBaseBuilder.Save(go);
    }

    static Shockwave Sphere(GameObject parent, string name, Material material, float radius, float duration)
    {
        GameBaseBuilder.Part(parent, PrimitiveType.Sphere, name, Vector3.zero, Vector3.zero, Vector3.one, material);
        var go = parent.transform.Find(name).gameObject;
        go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var wave = go.AddComponent<Shockwave>();
        wave.radius = radius;
        wave.duration = duration;
        return wave;
    }

    // Material transparente que SUMA su color a lo que hay detrás: parece luz.
    // Son los mismos ajustes que pone el Inspector con Surface = Transparent y Blending = Additive.
    static Material Glow(string name, Color color)
    {
        var mat = GameBaseBuilder.Unlit(name, color);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 2f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", 0f); // las dos caras: la onda también se ve desde dentro
        mat.doubleSidedGI = true;
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Chorro de burbujas que se quedan en el agua (simulación en el mundo) y suben despacio.
    static ParticleSystem Bubbles(Transform parent, string name, Vector3 position, float rate, float size, float life)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;

        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particles.main;
        main.playOnAwake = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.8f);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.35f, size);
        main.gravityModifier = -0.15f; // negativa: hacia arriba
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = particles.emission;
        emission.rateOverTime = rate;

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = size * 0.3f;

        var sizeOverLife = particles.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

        var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = sphere.GetComponent<MeshFilter>().sharedMesh;
        renderer.sharedMaterial = GameBaseBuilder.Unlit("FX_Bubbles", Bubble);
        Object.DestroyImmediate(sphere);
        return particles;
    }

    // ==================== escenas ====================

    static void BuildScene(string name)
    {
        string path = GameBaseBuilder.ScenePath(name);
        if (!File.Exists(path)) return;
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

        // Include: los botones de pausa y game over están en paneles desactivados o por activar
        foreach (var button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
            GameBaseBuilder.GetOrAdd<ButtonSound>(button.gameObject);

        if (name == SceneNames.Menu) UpdateControlsHelp();
        if (name == SceneNames.Level) EquipShip();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    // GameBaseBuilder no rehace el menú si ya existe, así que el texto se actualiza aquí.
    static void UpdateControlsHelp()
    {
        var help = GameObject.Find("Help");
        if (help != null) help.GetComponent<Text>().text = GameBaseBuilder.ControlsHelp;
    }

    static void EquipShip()
    {
        var ship = Object.FindAnyObjectByType<PlayerShipController>().gameObject;
        GameBaseBuilder.TryLoad("Bomb", out var bomb);
        GameBaseBuilder.GetOrAdd<ShipBombs>(ship).bombPrefab = bomb.GetComponent<Bomb>();
        GameBaseBuilder.GetOrAdd<BarrelRoll>(ship).trail = RollTrail(ship.transform);
    }

    // Un chorro en cada punta de las aletas (que miden 3 de lado a lado).
    static Transform RollTrail(Transform ship)
    {
        var existing = ship.Find("RollTrail");
        if (existing != null) return existing;

        var trail = new GameObject("RollTrail").transform;
        trail.SetParent(ship, false);
        Bubbles(trail, "Left", new Vector3(-1.5f, 0f, -0.3f), 110f, 0.34f, 0.8f);
        Bubbles(trail, "Right", new Vector3(1.5f, 0f, -0.3f), 110f, 0.34f, 0.8f);
        return trail;
    }
}
