using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Construye el nivel: decorado de los tres biomas y colocación de enemigos y obstáculos.
// Lo llama GameBaseBuilder. Usa una semilla fija, así que el nivel sale siempre igual.
public static class LevelBuilder
{
    // A 10 unidades por segundo: 260 s de recorrido más el combate final, unos 5 minutos.
    public static readonly float[] StartPoints = { 0f, 850f, 1750f, 2600f };

    const float FloorY = -8f;
    const float LevelEnd = 2800f;

    // Zona del combate final: aquí el boss nada por los lados y por encima, así que no hay nada alto
    const float ArenaStart = 2560f, ArenaEnd = 2690f;
    const string Root = "Assets/_Deepfall";

    // Prefabs que se colocan en el nivel. Si alguno no existe todavía, se avisa y se sustituye
    // por el enemigo 1 (o se omite, si es un obstáculo).
    const string Drifter = "EnemyDrifter";
    const string Turret = "EnemyTurret";
    const string Charger = "EnemyCharger";
    const string ObstacleA = "ObstacleTentacle";
    const string ObstacleB = "ObstacleVent";

    // Ítems. En cada grupo con premio lo suelta un solo enemigo, el del centro.
    const string Ring = "ItemSupplyRing";
    const string Laser = "ItemLaserUpgrade";
    const string ExtraBomb = "ItemExtraBomb";

    static System.Random rng;

    // ==================== enemigos y obstáculos ====================

    enum Shape { Single, Row, Column, Arrow, Wave }

    struct Group
    {
        public float z; public string prefab; public Shape shape; public int count; public float x, y; public string drop;
        public Group(float z, string prefab, Shape shape, int count = 1, float x = 0f, float y = 0f, string drop = null)
        { this.drop = drop; this.z = z; this.prefab = prefab; this.shape = shape; this.count = count; this.x = x; this.y = y; }
    }

    // Cada zona presenta primero lo nuevo por separado y después lo combina.
    static readonly Group[] Groups =
    {
        // --- Llanura de coral: aprender a moverse y apuntar ---
        new Group(75, Drifter, Shape.Single, 1, 0, 1),
        new Group(125, Drifter, Shape.Row, 2),
        new Group(180, Drifter, Shape.Row, 3, 0, 1),
        new Group(240, Drifter, Shape.Wave, 4, drop: Laser),
        new Group(320, Turret, Shape.Single, 1, -6, -4),
        new Group(370, Turret, Shape.Single, 1, 6, -4),
        new Group(415, Drifter, Shape.Arrow, 3, drop: Ring),
        new Group(490, ObstacleA, Shape.Single),
        new Group(540, Drifter, Shape.Column, 3, -4),
        new Group(585, Drifter, Shape.Column, 3, 4, drop: ExtraBomb),
        new Group(650, Turret, Shape.Row, 2, 0, -4),
        new Group(700, ObstacleA, Shape.Single),
        new Group(750, Drifter, Shape.Arrow, 5, drop: Laser),

        // --- Cementerio de gigantes: aparecen las criaturas que embisten ---
        new Group(930, Charger, Shape.Single, 1, 0, 1),
        new Group(985, Charger, Shape.Row, 2, drop: Ring),
        new Group(1050, Turret, Shape.Row, 2, 0, -4),
        new Group(1110, Drifter, Shape.Wave, 5, drop: Laser),
        new Group(1200, ObstacleB, Shape.Single, 1, -4),
        new Group(1245, ObstacleB, Shape.Single, 1, 4),
        new Group(1300, Charger, Shape.Row, 2, 0, 2, drop: ExtraBomb),
        new Group(1365, Drifter, Shape.Row, 4, 0, -1),
        new Group(1430, Turret, Shape.Row, 3, 0, -4, drop: Ring),
        new Group(1500, ObstacleA, Shape.Single),
        new Group(1555, Charger, Shape.Arrow, 3, drop: Laser),
        new Group(1640, Drifter, Shape.Arrow, 5, drop: Ring),

        // --- El abismo: todo mezclado y más seguido ---
        new Group(1825, Charger, Shape.Row, 2),
        new Group(1875, Turret, Shape.Row, 2, 0, -4, drop: Laser),
        new Group(1930, ObstacleB, Shape.Row, 2),
        new Group(1980, Drifter, Shape.Wave, 6, drop: Ring),
        new Group(2070, Charger, Shape.Arrow, 3, drop: ExtraBomb),
        new Group(2125, ObstacleA, Shape.Single),
        new Group(2175, Turret, Shape.Row, 3, 0, -4, drop: Laser),
        new Group(2230, Drifter, Shape.Row, 4, 0, 1, drop: Ring),
        new Group(2285, ObstacleB, Shape.Row, 2),
        new Group(2335, Charger, Shape.Row, 3, drop: ExtraBomb),
        new Group(2395, Drifter, Shape.Arrow, 5, drop: Ring),
        new Group(2450, ObstacleA, Shape.Single),
        new Group(2500, Charger, Shape.Arrow, 3, drop: Ring),
    };

    public static void PlaceEnemies(Transform parent)
    {
        var missing = new HashSet<string>();
        int tentacles = 0;
        foreach (var group in Groups)
        {
            var prefab = LoadPrefab(group.prefab);
            if (prefab == null)
            {
                missing.Add(group.prefab);
                if (group.prefab == ObstacleA || group.prefab == ObstacleB) continue;
                prefab = LoadPrefab(Drifter);
            }
            for (int i = 0; i < group.count; i++)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                go.transform.position = Position(group, i);

                if (group.drop != null && i == group.count / 2)
                {
                    var itemDrop = go.GetComponent<ItemDrop>();
                    itemDrop.itemPrefab = LoadPrefab(group.drop).GetComponent<ItemPickup>();
                    KeepChanges(itemDrop);
                }

                // Cada tentáculo pilla a la nave en un punto distinto del barrido: centro, derecha, izquierda
                if (go.TryGetComponent(out ObstacleTentacle tentacle))
                {
                    tentacle.phase = new[] { 90f, 0f, 180f }[tentacles++ % 3];
                    KeepChanges(tentacle);
                }

                // En una pareja de fumarolas, cuando una escupe la otra está en calma: siempre hay un lado libre
                if (go.TryGetComponent(out ObstacleVent vent))
                {
                    vent.startOffset = i % 2 == 0 ? 1f : 2.75f;
                    KeepChanges(vent);
                }
            }
        }
        foreach (string name in missing)
            Debug.LogWarning("Nivel: todavía no existe el prefab " + name + ", se usa un sustituto.");
    }

    // Cambiar un valor en la copia de un prefab que hay en la escena es un "override". Desde código
    // hay que registrarlo: si no, al guardar la escena se perdería.
    static void KeepChanges(Object component) => PrefabUtility.RecordPrefabInstancePropertyModifications(component);

    static Vector3 Position(Group g, int i)
    {
        float centered = i - (g.count - 1) * 0.5f; // -1, 0, 1 para tres; -0,5 y 0,5 para dos
        switch (g.shape)
        {
            case Shape.Row: return new Vector3(g.x + centered * Mathf.Min(8f, 13f / g.count), g.y, g.z);
            case Shape.Column: return new Vector3(g.x, g.y + centered * 3.2f, g.z);
            case Shape.Arrow: return new Vector3(g.x + centered * 3.2f, g.y, g.z + Mathf.Abs(centered) * 7f);
            case Shape.Wave: return new Vector3(g.x + Mathf.Sin(i * 1.4f) * 5f, g.y + Mathf.Cos(i * 1.4f) * 2f, g.z + i * 11f);
            default: return new Vector3(g.x, g.y, g.z);
        }
    }

    // ==================== decorado ====================

    public static void BuildEnvironment(Transform rail, Camera cam, Light sun)
    {
        rng = new System.Random(42);
        Remove("Seabed"); // el fondo provisional
        Remove("Environment");
        foreach (string folder in new[] { "Models", "Prefabs/Scenery" }) EnsureFolder(folder);

        var root = new GameObject("Environment").transform;
        BuildFloor(Child(root, "Floor"));

        // Todo lo que cuelga de "Solid" hace daño al chocar; "Decoration" se puede atravesar.
        var solid = Child(root, "Solid");
        solid.gameObject.AddComponent<ContactDamage>().damage = 25;
        var decoration = Child(root, "Decoration");

        CoralPlain(solid, decoration);
        Graveyard(solid, decoration);
        Abyss(solid, decoration);

        SetupBiomes(root, rail, cam, sun);
        SetupBubbles(rail);
        cam.farClipPlane = 220f; // más allá la niebla lo tapa todo: no hace falta dibujarlo
    }

    static void BuildFloor(Transform parent)
    {
        const float length = 200f;
        var mesh = SaveMesh(SceneryMeshes.Seabed("Seabed", 200f, length, 5f));
        Material[] mats =
        {
            Mat("Floor_Coral", new Color(0.72f, 0.64f, 0.46f)),
            Mat("Floor_Graveyard", new Color(0.36f, 0.42f, 0.46f)),
            Mat("Floor_Abyss", new Color(0.15f, 0.13f, 0.26f)),
        };
        for (float z = -100f; z < LevelEnd; z += length)
        {
            var tile = new GameObject("Floor_" + z, typeof(MeshFilter), typeof(MeshRenderer));
            tile.transform.SetParent(parent);
            tile.transform.position = new Vector3(0f, FloorY, z);
            tile.GetComponent<MeshFilter>().sharedMesh = mesh;
            tile.GetComponent<MeshRenderer>().sharedMaterial = mats[BiomeAt(z + length * 0.5f)];
            // Collider para que láser y bombas choquen con el suelo en lugar de atravesarlo.
            // No cuelga de "Solid", así que no lleva ContactDamage: la nave no llega a tocarlo.
            tile.AddComponent<MeshCollider>();
            tile.isStatic = true;
        }
    }

    static int BiomeAt(float z) => z >= StartPoints[2] ? 2 : z >= StartPoints[1] ? 1 : 0;

    static void CoralPlain(Transform solid, Transform decoration)
    {
        var rock = RockPrefab("Rock_Coral", new Color(0.36f, 0.42f, 0.44f));
        GameObject[] corals =
        {
            CoralPrefab("Coral_Pink", new Color(0.95f, 0.36f, 0.50f)),
            CoralPrefab("Coral_Orange", new Color(0.98f, 0.55f, 0.22f)),
            CoralPrefab("Coral_Purple", new Color(0.58f, 0.36f, 0.82f)),
        };
        var kelp = KelpPrefab();

        for (float z = 10f; z < 850f; z += 11f)
        {
            Scatter(rock, solid, z, 13f, 45f, 2.5f, 7f);
            Scatter(Pick(corals), decoration, z, 5f, 26f, 1f, 2.4f);
            Scatter(Pick(corals), decoration, z, 10f, 34f, 1.2f, 3f);
            Scatter(kelp, decoration, z, 10f, 36f, 0.9f, 1.7f);
        }
        // Rocas dentro del recorrido: hay que esquivarlas
        foreach (float z in new[] { 285f, 455f, 620f, 800f })
            Place(rock, solid, new Vector3(Side() * Range(3f, 6f), FloorY, z), Range(5f, 6.5f));
    }

    static void Graveyard(Transform solid, Transform decoration)
    {
        var rock = RockPrefab("Rock_Grave", new Color(0.24f, 0.30f, 0.35f));
        var column = ColumnPrefab("Column_Grave", new Color(0.28f, 0.34f, 0.38f));
        var arch = ArchPrefab("Arch_Grave", new Color(0.28f, 0.34f, 0.38f), 13f, 1.7f, 0.25f);
        var rib = ArchPrefab("Rib", new Color(0.80f, 0.80f, 0.70f), 15.5f, 0.7f, 0.12f);
        var kelp = KelpPrefab();

        for (float z = 860f; z < 1750f; z += 11f)
        {
            Scatter(column, solid, z, 18f, 42f, 1.4f, 2.8f);
            Scatter(rock, solid, z, 13f, 30f, 2f, 5f);
            if (rng.Next(3) == 0) Scatter(kelp, decoration, z, 11f, 30f, 0.8f, 1.4f);
        }
        // Esqueletos: hileras de costillas que se atraviesan por dentro
        foreach (float start in new[] { 895f, 1150f, 1590f })
            for (int i = 0; i < 7; i++)
                Place(rib, solid, new Vector3(0f, FloorY - 1f, start + i * 8f), 1f - Mathf.Abs(i - 3) * 0.02f, 0f);
        // Arcos bajos: obligan a bajar
        foreach (float z in new[] { 1020f, 1275f, 1465f, 1700f })
            Place(arch, solid, new Vector3(0f, FloorY - 1f, z), 1f, 0f);
        // Columnas en el recorrido
        foreach (float z in new[] { 1085f, 1335f, 1400f, 1530f })
            Place(column, solid, new Vector3(Side() * Range(2f, 5f), FloorY - 1f, z), 1.3f);
    }

    static void Abyss(Transform solid, Transform decoration)
    {
        var rock = RockPrefab("Rock_Abyss", new Color(0.13f, 0.12f, 0.22f));
        var column = ColumnPrefab("Column_Abyss", new Color(0.14f, 0.12f, 0.24f));
        var arch = ArchPrefab("Arch_Abyss", new Color(0.16f, 0.13f, 0.27f), 13f, 1.7f, 0.25f);
        GameObject[] crystals =
        {
            CrystalPrefab("Crystal_Cyan", new Color(0.25f, 0.95f, 0.95f)),
            CrystalPrefab("Crystal_Magenta", new Color(0.95f, 0.30f, 0.80f)),
            CrystalPrefab("Crystal_Green", new Color(0.45f, 1f, 0.50f)),
        };

        for (float z = 1760f; z < LevelEnd; z += 11f)
        {
            bool arena = z > ArenaStart && z < ArenaEnd;
            if (arena) Scatter(column, solid, z, 52f, 70f, 1.4f, 3.2f);
            else Scatter(column, solid, z, 16f, 40f, 1.4f, 3.2f);
            Scatter(rock, solid, z, 13f, 30f, arena ? 1f : 2f, arena ? 2.5f : 5f);
            Scatter(Pick(crystals), decoration, z, 6f, 24f, 0.8f, 2f);
            Scatter(Pick(crystals), decoration, z, 10f, 30f, 1f, 2.6f);
        }
        foreach (float z in new[] { 1900f, 2155f, 2370f })
            Place(arch, solid, new Vector3(0f, FloorY - 1f, z), 1f, 0f);
        foreach (float z in new[] { 1800f, 2045f, 2205f, 2310f, 2425f, 2480f, 2545f })
            Place(column, solid, new Vector3(Side() * Range(2f, 5f), FloorY - 1f, z), 1.3f);
    }

    // Trozo de fondo marino para el menú (arrecife) y los créditos (abismo), con las piezas del nivel.
    public static void BuildBackdrop(Transform view, Camera cam, Light sun, bool abyss)
    {
        rng = new System.Random(abyss ? 11 : 5);
        var root = new GameObject("Environment").transform;

        var floor = new GameObject("Floor", typeof(MeshFilter), typeof(MeshRenderer));
        floor.transform.SetParent(root);
        floor.transform.position = new Vector3(0f, FloorY, -40f);
        floor.GetComponent<MeshFilter>().sharedMesh = SaveMesh(SceneryMeshes.Seabed("Seabed", 200f, 200f, 5f));
        floor.GetComponent<MeshRenderer>().sharedMaterial = abyss
            ? Mat("Floor_Abyss", new Color(0.15f, 0.13f, 0.26f)) : Mat("Floor_Coral", new Color(0.72f, 0.64f, 0.46f));

        GameObject Piece(string name) => LoadPrefab("Scenery/" + name);
        GameObject[] small = abyss
            ? new[] { Piece("Crystal_Cyan"), Piece("Crystal_Magenta"), Piece("Crystal_Green") }
            : new[] { Piece("Coral_Pink"), Piece("Coral_Orange"), Piece("Coral_Purple") };
        // En el abismo se empieza más lejos: los cristales brillan mucho y taparían el texto
        for (float z = abyss ? 26f : 14f; z < 130f; z += 7f)
        {
            Scatter(Pick(small), root, z, abyss ? 4f : 2f, 24f, 0.9f, abyss ? 1.6f : 2.3f);
            Scatter(Pick(small), root, z, 8f, 30f, 1f, 2.6f);
            Scatter(Piece(abyss ? "Rock_Abyss" : "Rock_Coral"), root, z, 11f, 42f, 2f, 5.5f);
            if (abyss) Scatter(Piece("Column_Abyss"), root, z, 17f, 45f, 1.4f, 3f);
            else if (z > 20f) Scatter(Piece("Kelp"), root, z, 8f, 34f, 0.9f, 1.7f);
        }

        var biome = Biomes()[abyss ? 2 : 0];
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = biome.ambientColor;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = cam.backgroundColor = biome.waterColor;
        RenderSettings.fogDensity = biome.fogDensity;
        sun.color = biome.lightColor;
        sun.intensity = biome.lightIntensity;
        sun.transform.rotation = Quaternion.Euler(50f, 25f, 0f);
        cam.farClipPlane = 220f;
        SetupBubbles(view);
    }

    static void SetupBiomes(Transform root, Transform rail, Camera cam, Light sun)
    {
        var controller = root.gameObject.AddComponent<BiomeController>();
        controller.rail = rail;
        controller.cam = cam;
        controller.sun = sun;
        controller.headlight = rail.Find("PlayerShip/Headlight").GetComponent<Light>(); // lo crea ShipBuilder, que va antes
        controller.biomes = Biomes();
    }

    static BiomeController.Biome[] Biomes() => new[]
    {
        new BiomeController.Biome
        {
            title = "CORAL PLAINS", startZ = StartPoints[0], fogDensity = 0.016f,
            waterColor = new Color(0.04f, 0.36f, 0.48f), ambientColor = new Color(0.26f, 0.46f, 0.54f),
            lightColor = new Color(0.80f, 0.97f, 1f), lightIntensity = 1.5f,
        },
        new BiomeController.Biome
        {
            title = "GIANTS' GRAVEYARD", startZ = StartPoints[1], fogDensity = 0.019f,
            waterColor = new Color(0.04f, 0.20f, 0.23f), ambientColor = new Color(0.18f, 0.32f, 0.34f),
            lightColor = new Color(0.60f, 0.88f, 0.85f), lightIntensity = 1.2f, headlightIntensity = 1500f,
        },
        new BiomeController.Biome
        {
            title = "THE ABYSS", startZ = StartPoints[2], fogDensity = 0.021f,
            waterColor = new Color(0.03f, 0.03f, 0.11f), ambientColor = new Color(0.30f, 0.27f, 0.50f),
            lightColor = new Color(0.55f, 0.55f, 1f), lightIntensity = 0.9f, headlightIntensity = 3500f,
        },
    };

    // Burbujas que cuelgan del raíl: al avanzar, pasan por los lados y dan sensación de velocidad.
    static void SetupBubbles(Transform rail)
    {
        var old = rail.Find("Bubbles");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var go = new GameObject("Bubbles");
        go.transform.SetParent(rail, false);
        go.transform.localPosition = new Vector3(0f, -2f, 45f);
        var particles = go.AddComponent<ParticleSystem>();

        var main = particles.main;
        main.startLifetime = 7f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.22f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.prewarm = true;
        main.maxParticles = 400;

        var emission = particles.emission;
        emission.rateOverTime = 45f;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(50f, 18f, 40f);

        // Los tres ejes han de usar el mismo tipo de valor, por eso X y Z también son "entre dos"
        var velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = SaveMesh(SceneryMeshes.Lathe("Bubble",
            new[] { -0.5f, -0.25f, 0.25f, 0.5f }, new[] { 0f, 0.45f, 0.45f, 0f }, 6, 0f, rng));
        renderer.sharedMaterial = Mat("Bubble", new Color(0.65f, 0.95f, 1f), true);
    }

    // ==================== piezas ====================

    static GameObject RockPrefab(string name, Color color) => Piece(name, color, false, true, go =>
        AddMesh(go, SceneryMeshes.Lathe(name, new[] { -0.4f, 0f, 0.5f, 0.95f, 1.15f },
            new[] { 0.6f, 0.95f, 0.9f, 0.5f, 0f }, 7, 0.22f, rng)));

    static GameObject ColumnPrefab(string name, Color color) => Piece(name, color, false, true, go =>
        AddMesh(go, SceneryMeshes.Lathe(name, new[] { 0f, 2f, 5f, 9f, 13f, 16f, 18f },
            new[] { 2.4f, 1.5f, 1.15f, 1f, 1.2f, 0.8f, 0f }, 7, 0.2f, rng)));

    static GameObject ArchPrefab(string name, Color color, float radius, float thickness, float jitter) =>
        Piece(name, color, false, true, go =>
            AddMesh(go, SceneryMeshes.Arch(name, radius, thickness, 12, 6, jitter, rng)));

    static GameObject CoralPrefab(string name, Color color) => Piece(name, color, false, false, go =>
    {
        var branch = SceneryMeshes.Lathe(name, new[] { 0f, 0.6f, 1.3f, 1.6f }, new[] { 0.2f, 0.15f, 0.17f, 0f }, 5, 0.15f, rng);
        for (int i = 0; i < 6; i++)
            AddMesh(go, branch, Quaternion.Euler(Range(12f, 48f), i * 60f + Range(-15f, 15f), 0f), Range(0.7f, 1.2f));
    });

    static GameObject CrystalPrefab(string name, Color color) => Piece(name, color, true, false, go =>
    {
        var shard = SceneryMeshes.Lathe(name, new[] { 0f, 1.5f, 2.1f }, new[] { 0.22f, 0.3f, 0f }, 5, 0.08f, rng);
        for (int i = 0; i < 4; i++)
            AddMesh(go, shard, Quaternion.Euler(i == 0 ? 4f : Range(20f, 42f), i * 120f, 0f), i == 0 ? 1.2f : Range(0.5f, 0.9f));
    });

    static GameObject KelpPrefab() => Piece("Kelp", new Color(0.20f, 0.58f, 0.36f), false, false, go =>
    {
        var blade = SceneryMeshes.Lathe("Kelp", new[] { 0f, 1.5f, 3f, 4.5f, 6f, 7f },
            new[] { 0.14f, 0.26f, 0.16f, 0.26f, 0.15f, 0f }, 4, 0.3f, rng);
        for (int i = 0; i < 4; i++)
        {
            var part = AddMesh(go, blade, Quaternion.Euler(Range(2f, 12f), i * 90f, 0f), Range(0.6f, 1.1f));
            part.transform.localPosition = new Vector3(Range(-0.7f, 0.7f), 0f, Range(-0.7f, 0.7f));
        }
    });

    // Crea el prefab la primera vez. Para rehacerlo con otros valores, hay que borrarlo antes.
    static GameObject Piece(string name, Color color, bool glow, bool solid, Action<GameObject> build)
    {
        string path = Root + "/Prefabs/Scenery/" + name + ".prefab";
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab != null) return prefab;

        var go = new GameObject(name);
        build(go);
        foreach (var r in go.GetComponentsInChildren<Renderer>())
        {
            r.sharedMaterial = Mat(name, color, glow);
            if (solid) r.gameObject.AddComponent<MeshCollider>();
        }
        foreach (var t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
        prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static GameObject AddMesh(GameObject parent, Mesh mesh, Quaternion? rotation = null, float scale = 1f)
    {
        var go = new GameObject("Mesh", typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent.transform, false);
        go.transform.localRotation = rotation ?? Quaternion.identity;
        go.transform.localScale = Vector3.one * scale;
        go.GetComponent<MeshFilter>().sharedMesh = AssetDatabase.Contains(mesh) ? mesh : SaveMesh(mesh);
        return go;
    }

    // ==================== utilidades ====================

    // Uno a cada lado del recorrido, a una distancia del centro entre near y far
    static void Scatter(GameObject prefab, Transform parent, float z, float near, float far, float minScale, float maxScale)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            float x = Range(near, far);
            // El suelo sube hacia los lados (ver SceneryMeshes.Seabed); se hunde un poco para que no flote
            float y = FloorY + Mathf.Max(0f, x - 14f) * 0.2f - 0.6f;
            Place(prefab, parent, new Vector3(side * x, y, z + Range(-5f, 5f)), Range(minScale, maxScale));
        }
    }

    static void Place(GameObject prefab, Transform parent, Vector3 position, float scale, float? angle = null)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, angle ?? Range(0f, 360f), 0f));
        go.transform.localScale = Vector3.one * scale;
    }

    static GameObject LoadPrefab(string name) =>
        AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Prefabs/" + name + ".prefab");

    // Si la malla ya existe se conserva: los prefabs la están usando.
    static Mesh SaveMesh(Mesh mesh)
    {
        string path = Root + "/Models/" + mesh.name + ".asset";
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static Material Mat(string name, Color color, bool unlit = false)
    {
        string path = Root + "/Materials/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;
        mat = new Material(Shader.Find("Universal Render Pipeline/" + (unlit ? "Unlit" : "Lit")));
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    static Transform Child(Transform parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent);
        return go.transform;
    }

    static void Remove(string name)
    {
        var go = GameObject.Find(name);
        if (go != null) Object.DestroyImmediate(go);
    }

    static void EnsureFolder(string relative)
    {
        string parent = Root;
        foreach (string part in relative.Split('/'))
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + part)) AssetDatabase.CreateFolder(parent, part);
            parent += "/" + part;
        }
    }

    static T Pick<T>(T[] options) => options[rng.Next(options.Length)];
    static float Side() => rng.Next(2) == 0 ? -1f : 1f;
    static float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
}
