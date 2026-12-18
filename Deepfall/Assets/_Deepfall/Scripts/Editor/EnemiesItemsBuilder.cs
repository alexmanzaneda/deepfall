using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Herramienta de EDITOR: menú "Deepfall → Crear enemigos, ítems y obstáculos".
// Crea los prefabs que falten en Prefabs/. Los que ya existen NO se tocan, para no perder lo
// que se haya ajustado en el Inspector: para rehacer uno, se borra y se vuelve a ejecutar.
public static class EnemiesItemsBuilder
{
    const string Root = "Assets/_Deepfall";
    const string Materials = Root + "/Materials";
    const string Prefabs = Root + "/Prefabs";

    // Todo lo que está a punto de hacer daño usa el mismo color: el jugador aprende uno solo.
    static readonly Color Danger = new Color(1f, 0.16f, 0.10f);

    static readonly Color Abyss = new Color(0.10f, 0.20f, 0.42f);   // cuerpo del depredador
    static readonly Color Belly = new Color(0.22f, 0.42f, 0.62f);
    static readonly Color Lure = new Color(0.65f, 1f, 0.35f);       // bioluminiscencia verde
    static readonly Color Bone = new Color(0.93f, 0.90f, 0.78f);
    static readonly Color Shell = new Color(0.36f, 0.16f, 0.30f);   // caparazón del erizo
    static readonly Color Spine = new Color(0.95f, 0.50f, 0.28f);
    static readonly Color Amber = new Color(1f, 0.82f, 0.30f);
    static readonly Color Flesh = new Color(0.62f, 0.16f, 0.34f);   // tentáculo
    static readonly Color Sucker = new Color(1f, 0.62f, 0.62f);
    static readonly Color Rock = new Color(0.20f, 0.24f, 0.30f);
    static readonly Color Lava = new Color(1f, 0.42f, 0.08f);
    static readonly Color LavaCore = new Color(1f, 0.85f, 0.35f);
    static readonly Color Ember = new Color(0.45f, 0.12f, 0.08f);
    static readonly Color Shield = new Color(0.35f, 1f, 0.70f);
    static readonly Color Bubble = new Color(0.65f, 0.95f, 1f, 0.15f);
    static readonly Color Sand = new Color(0.55f, 0.50f, 0.38f);

    [MenuItem("Deepfall/Crear enemigos, ítems y obstáculos")]
    public static void Build()
    {
        if (!TryLoad("EnemyBullet", out _))
        {
            Debug.LogError("Deepfall: falta EnemyBullet. Ejecuta antes \"Deepfall → Montar base del juego\".");
            return;
        }

        BuildTurretSpike();
        BuildTurret();
        UseSpikesInTurret();
        BuildCharger();
        AddItemDropToDrifter();
        BuildItems();
        BuildTentacle();
        BuildVent();

        AssetDatabase.SaveAssets();
        Debug.Log("Deepfall: enemigos, ítems y obstáculos creados en " + Prefabs);
    }

    // ==================== enemigos ====================

    static void BuildTurret()
    {
        if (TryLoad("EnemyTurret", out _)) return;
        var shell = Lit("Enemy_TurretShell", Shell, 0.35f);
        var spine = Lit("Enemy_TurretSpine", Spine, 0.5f);
        var calm = Unlit("Enemy_TurretEye", Amber);

        var go = new GameObject("EnemyTurret");
        var body = Empty(go.transform, "Body", Vector3.zero);
        Part(body, LowPolyMeshes.Sphere(), "Shell", Vector3.zero, Vector3.zero, Vector3.one * 2.4f, shell);

        // Púas repartidas en cuatro alturas, cada fila girada respecto a la anterior.
        // El ecuador queda libre porque es por donde se mueve el ojo.
        float[] heights = { -68f, -36f, 36f, 68f };
        int[] counts = { 4, 8, 8, 4 };
        for (int row = 0; row < heights.Length; row++)
            for (int i = 0; i < counts[row]; i++)
            {
                var dir = Quaternion.Euler(heights[row], (i + row * 0.5f) * 360f / counts[row], 0f) * Vector3.forward;
                AddSpine(body, dir, spine);
            }
        AddSpine(body, Vector3.up, spine);

        var pivot = Empty(go.transform, "AimPivot", Vector3.zero);
        pivot.localRotation = Quaternion.Euler(0f, 180f, 0f); // en el editor mira hacia el jugador
        var eye = Part(pivot, LowPolyMeshes.Sphere(), "Eye", new Vector3(0f, 0f, 1.2f), Vector3.zero, Vector3.one * 0.95f, calm);

        // Tallo que la ancla al fondo. Lo que sobra queda enterrado bajo la arena.
        Part(go.transform, LowPolyMeshes.Cylinder(), "Stalk", new Vector3(0f, -15f, 0f), Vector3.zero, new Vector3(0.28f, 14f, 0.28f), shell);

        go.AddComponent<SphereCollider>().radius = 1.5f;
        AddEnemyParts(go, 6, 25, Burst("FX_TurretDeath", Spine, 45, 12f, 0.5f, 0.8f));

        var turret = go.AddComponent<EnemyTurret>();
        TryLoad("TurretSpike", out var bullet);
        turret.bulletPrefab = bullet.GetComponent<EnemyBullet>();
        turret.body = body;
        turret.aimPivot = pivot;
        turret.eye = eye;
        turret.calmMaterial = calm;
        turret.warningMaterial = Unlit("Danger", Danger);
        turret.shotEffect = Burst("FX_TurretShot", Danger, 10, 5f, 0.25f, 0.35f);
        Save(go);
    }

    // El proyectil del erizo: una de sus púas, lanzada. Copia daño, velocidad y efecto de impacto
    // de EnemyBullet para que solo cambie el aspecto, no la dificultad.
    static void BuildTurretSpike()
    {
        if (TryLoad("TurretSpike", out _)) return;
        TryLoad("EnemyBullet", out var original);
        var originalDamage = original.GetComponent<ContactDamage>();
        var originalBullet = original.GetComponent<EnemyBullet>();
        // Rojo de peligro y no naranja de púa: todo lo que hace daño es rojo, y además brilla
        // con el bloom y se ve mejor entre la niebla.
        var red = Unlit("EnemyBullet", Danger);

        var go = new GameObject("TurretSpike");

        // La púa gira sobre su eje mientras vuela. Gira solo el modelo, un hijo: la raíz es la
        // que mueve EnemyBullet y así el giro, que es puro adorno, no la afecta.
        var spin = Empty(go.transform, "Spin", Vector3.zero);
        spin.gameObject.AddComponent<Propeller>().speed = 720f;
        // El cono tiene la punta en +Y y la base en Y = 0: girado 90° en X apunta a +Z, y
        // retrasado media longitud queda centrado en la raíz.
        const float Length = 1.5f;
        Part(spin, LowPolyMeshes.Cone(), "Visual", new Vector3(0f, 0f, -Length * 0.5f), new Vector3(90f, 0f, 0f),
            new Vector3(0.34f, Length, 0.34f), red);

        var col = go.AddComponent<CapsuleCollider>();
        col.isTrigger = true;
        col.direction = 2; // eje Z, a lo largo de la púa
        col.radius = 0.3f;
        col.height = Length;
        Kinematic(go);

        var damage = go.AddComponent<ContactDamage>();
        damage.damage = originalDamage.damage;
        damage.destroyOnHit = true;
        damage.hitEffect = originalDamage.hitEffect;

        var bullet = go.AddComponent<EnemyBullet>();
        bullet.speed = originalBullet.speed;
        bullet.lifetime = originalBullet.lifetime;
        Save(go);
    }

    // Si el erizo ya existía, BuildTurret no lo toca: aquí solo se le cambia el proyectil.
    static void UseSpikesInTurret()
    {
        if (!TryLoad("EnemyTurret", out var prefab) || !TryLoad("TurretSpike", out var spike)) return;
        var turret = prefab.GetComponent<EnemyTurret>();
        var spikeBullet = spike.GetComponent<EnemyBullet>();
        if (turret.bulletPrefab == spikeBullet) return;

        turret.bulletPrefab = spikeBullet;
        PrefabUtility.SavePrefabAsset(prefab);
    }

    static void AddSpine(Transform body, Vector3 dir, Material mat)
    {
        var part = Part(body, LowPolyMeshes.Cone(), "Spine", dir * 1.05f, Vector3.zero, new Vector3(0.34f, 1.15f, 0.34f), mat);
        part.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir); // la punta del cono es +Y
    }

    // La criatura se modela mirando a +Z, que es hacia donde apunta LookRotation.
    static void BuildCharger()
    {
        if (TryLoad("EnemyCharger", out _)) return;
        var skin = Lit("Enemy_ChargerSkin", Abyss, 0.4f);
        var belly = Lit("Enemy_ChargerBelly", Belly, 0.3f);
        var bone = Lit("Enemy_ChargerTeeth", Bone, 0.4f);
        var glow = Unlit("Enemy_ChargerGlow", Lure);
        var sphere = LowPolyMeshes.Sphere();
        var cone = LowPolyMeshes.Cone();

        var go = new GameObject("EnemyCharger");
        go.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // en el editor mira hacia el jugador
        var root = go.transform;
        Part(root, sphere, "Body", Vector3.zero, Vector3.zero, new Vector3(2.1f, 1.9f, 3.2f), skin);
        Part(root, sphere, "Belly", new Vector3(0f, -0.25f, 0f), Vector3.zero, new Vector3(1.8f, 1.6f, 2.9f), belly);

        // Fauces: cada mandíbula cuelga de una bisagra en la "garganta"
        var upper = Empty(root, "UpperJaw", new Vector3(0f, 0.1f, 0.7f));
        var lower = Empty(root, "LowerJaw", new Vector3(0f, -0.1f, 0.7f));
        var forwards = new Vector3(90f, 0f, 0f); // tumba el cono: la punta pasa de +Y a +Z
        Part(upper, cone, "Bone", new Vector3(0f, 0.2f, 0f), forwards, new Vector3(1.9f, 2.4f, 0.9f), skin);
        Part(lower, cone, "Bone", new Vector3(0f, -0.2f, 0f), forwards, new Vector3(1.7f, 2.1f, 0.8f), belly);
        for (int i = 0; i < 4; i++)
        {
            float z = 0.6f + i * 0.38f;
            float x = 0.62f - i * 0.15f;
            foreach (int s in new[] { -1, 1 })
            {
                Part(upper, cone, "Tooth", new Vector3(s * x, 0.1f, z), new Vector3(180f, 0f, 0f), new Vector3(0.17f, 0.45f, 0.17f), bone);
                Part(lower, cone, "Tooth", new Vector3(s * x * 0.9f, -0.1f, z - 0.1f), Vector3.zero, new Vector3(0.17f, 0.45f, 0.17f), bone);
            }
        }

        var glowParts = new List<Renderer>();
        foreach (int s in new[] { -1, 1 })
        {
            glowParts.Add(Part(root, sphere, "Eye", new Vector3(s * 0.72f, 0.55f, 0.85f), Vector3.zero, Vector3.one * 0.5f, glow));
            Part(root, cone, "Fin", new Vector3(s * 0.85f, -0.1f, -0.2f), new Vector3(0f, 0f, s * -105f), new Vector3(0.9f, 1.7f, 0.15f), belly);
        }
        Part(root, cone, "DorsalFin", new Vector3(0f, 0.75f, -0.5f), new Vector3(-30f, 0f, 0f), new Vector3(0.15f, 1.4f, 1.2f), belly);

        // Señuelo luminoso: es lo primero que se ve entre la niebla
        Part(root, LowPolyMeshes.Cylinder(), "LureStalk", new Vector3(0f, 0.8f, 0.4f), new Vector3(40f, 0f, 0f), new Vector3(0.1f, 1.6f, 0.1f), skin);
        glowParts.Add(Part(root, sphere, "LureBulb", new Vector3(0f, 2.05f, 1.45f), Vector3.zero, Vector3.one * 0.55f, glow));

        // Cola: cadena de articulaciones, cada una hija de la anterior
        var tail = new Transform[4];
        Transform parent = root;
        for (int i = 0; i < tail.Length; i++)
        {
            tail[i] = Empty(parent, "Tail_" + i, new Vector3(0f, 0f, i == 0 ? -1.2f : -0.85f));
            float size = 1.35f - i * 0.28f;
            Part(tail[i], sphere, "Visual", new Vector3(0f, 0f, -0.35f), Vector3.zero, new Vector3(size, size, 1.4f), i % 2 == 0 ? belly : skin);
            parent = tail[i];
        }
        Part(parent, cone, "TailFin", new Vector3(0f, 0f, -0.3f), new Vector3(-90f, 0f, 0f), new Vector3(0.15f, 1.4f, 1.9f), belly);

        // Franja de aviso: un hijo de 1 de largo que empieza en el origen y que el script estira
        var lane = Empty(root, "Lane", Vector3.zero);
        Part(lane, LowPolyMeshes.Cylinder(), "Visual", Vector3.zero, forwards, new Vector3(0.6f, 1f, 0.6f), Transparent("Danger_Lane", new Color(Danger.r, Danger.g, Danger.b, 0.4f)));
        lane.gameObject.SetActive(false);

        var col = go.AddComponent<CapsuleCollider>();
        col.direction = 2; // eje Z
        col.radius = 1.15f;
        col.height = 4.6f;
        col.center = new Vector3(0f, 0f, 0.3f);
        AddEnemyParts(go, 9, 35, Burst("FX_ChargerDeath", Lure, 45, 12f, 0.45f, 0.8f));

        var charger = go.AddComponent<EnemyCharger>();
        charger.upperJaw = upper;
        charger.lowerJaw = lower;
        charger.tail = tail;
        charger.glowParts = glowParts.ToArray();
        charger.warningMaterial = Unlit("Danger", Danger);
        charger.lane = lane;
        if (TryLoad("FX_ShipHit", out var sparks)) charger.crashEffect = sparks; // chispas al estrellarse
        Save(go);
    }

    // EnemyDrifter lo crea GameBaseBuilder. Aquí solo le añadimos lo que le falta.
    static void AddItemDropToDrifter()
    {
        if (!TryLoad("EnemyDrifter", out var drifter) || drifter.GetComponent<ItemDrop>() != null) return;

        string path = AssetDatabase.GetAssetPath(drifter);
        var contents = PrefabUtility.LoadPrefabContents(path);
        contents.AddComponent<ItemDrop>();
        PrefabUtility.SaveAsPrefabAsset(contents, path);
        PrefabUtility.UnloadPrefabContents(contents);
    }

    // Lo que comparten los enemigos de esta herramienta: vida, parpadeo, daño por contacto e ítem.
    static void AddEnemyParts(GameObject go, int hp, int contactDamage, GameObject deathEffect)
    {
        Kinematic(go);
        var health = go.AddComponent<Health>();
        health.maxHealth = hp;
        health.deathEffect = deathEffect;
        go.AddComponent<HitFlash>();
        go.AddComponent<ContactDamage>().damage = contactDamage;
        go.AddComponent<ItemDrop>(); // qué suelta se elige en cada enemigo del nivel
    }

    // ==================== ítems ====================

    static void BuildItems()
    {
        var sphere = LowPolyMeshes.Sphere();
        var cone = LowPolyMeshes.Cone();
        var ring = LowPolyMeshes.Ring();

        if (!TryLoad("ItemSupplyRing", out _))
        {
            var visual = NewItem("ItemSupplyRing", out var item);
            var mat = Unlit("Item_Shield", Shield);
            Part(visual, ring, "Ring", Vector3.zero, Vector3.zero, new Vector3(2f, 2f, 2.4f), mat);
            Part(visual, sphere, "Core", Vector3.zero, Vector3.zero, Vector3.one * 0.5f, mat);
            SaveItem(item, ItemType.SupplyRing, Burst("FX_ItemShield", Shield, 40, 9f, 0.35f, 0.7f, true));
        }

        if (!TryLoad("ItemLaserUpgrade", out _))
        {
            var visual = NewItem("ItemLaserUpgrade", out var item);
            var mat = Lit("Item_Laser", Amber, 0.6f);
            // Cristal: dos conos unidos por la base
            Part(visual, cone, "Top", Vector3.zero, Vector3.zero, new Vector3(0.85f, 1f, 0.85f), mat);
            Part(visual, cone, "Bottom", Vector3.zero, new Vector3(180f, 0f, 0f), new Vector3(0.85f, 1f, 0.85f), mat);
            Part(visual, ring, "Orbit", Vector3.zero, new Vector3(75f, 0f, 0f), new Vector3(1.8f, 1.8f, 0.8f), Unlit("Item_LaserGlow", LavaCore));
            SaveItem(item, ItemType.LaserUpgrade, Burst("FX_ItemLaser", Amber, 40, 9f, 0.35f, 0.7f, true));
        }

        if (!TryLoad("ItemExtraBomb", out _))
        {
            var visual = NewItem("ItemExtraBomb", out var item);
            var band = Unlit("Item_BombBand", Lava);
            var shell = Lit("Item_BombShell", Belly, 0.3f);
            Part(visual, sphere, "Shell", Vector3.zero, Vector3.zero, Vector3.one * 1.3f, shell);
            Part(visual, ring, "Band", Vector3.zero, new Vector3(90f, 0f, 0f), new Vector3(1.6f, 1.6f, 1.6f), band);
            Part(visual, LowPolyMeshes.Cylinder(), "Cap", new Vector3(0f, 0.55f, 0f), Vector3.zero, new Vector3(0.5f, 0.35f, 0.5f), shell);
            Part(visual, sphere, "Fuse", new Vector3(0f, 1f, 0f), Vector3.zero, Vector3.one * 0.25f, band);
            SaveItem(item, ItemType.ExtraBomb, Burst("FX_ItemBomb", Lava, 40, 9f, 0.35f, 0.7f, true));
        }
    }

    // Los tres van dentro de una burbuja: se distinguen de un vistazo de lo que hace daño.
    static Transform NewItem(string name, out ItemPickup item)
    {
        var go = new GameObject(name);
        var visual = Empty(go.transform, "Visual", Vector3.zero);
        Part(visual, LowPolyMeshes.Sphere(), "Bubble", Vector3.zero, Vector3.zero, Vector3.one * 2.9f, Transparent("Item_Bubble", Bubble));

        var col = go.AddComponent<SphereCollider>();
        col.isTrigger = true; // el láser lo atraviesa
        col.radius = 1.6f;
        Kinematic(go);
        item = go.AddComponent<ItemPickup>();
        item.visual = visual;
        return visual;
    }

    static void SaveItem(ItemPickup item, ItemType type, GameObject effect)
    {
        item.type = type;
        item.pickupEffect = effect;
        Save(item.gameObject);
    }

    // ==================== obstáculos ====================
    // Se colocan con Y = 0, la altura del raíl, como el resto del nivel. Todo lo visible cuelga
    // de "Ground", que baja hasta el fondo marino (Y = -8).
    static Transform Ground(GameObject go) => Empty(go.transform, "Ground", new Vector3(0f, -8f, 0f));

    static void BuildTentacle()
    {
        if (TryLoad("ObstacleTentacle", out _)) return;
        var flesh = Lit("Obstacle_TentacleFlesh", Flesh, 0.45f);
        var sucker = Unlit("Obstacle_TentacleSucker", Sucker);
        const int count = 8;
        const float length = 1.9f;

        var go = new GameObject("ObstacleTentacle");
        var ground = Ground(go);
        Part(ground, LowPolyMeshes.Mound(), "Mound", new Vector3(0f, -0.2f, 0f), Vector3.zero, new Vector3(5.5f, 1.1f, 5.5f), Lit("Obstacle_Rock", Rock));

        var chain = Empty(ground, "Chain", Vector3.zero);
        var joints = new Transform[count];
        Transform parent = chain;
        for (int i = 0; i < count; i++)
        {
            joints[i] = Empty(parent, "Joint_" + i, i == 0 ? Vector3.zero : Vector3.up * length);
            float width = Mathf.Lerp(2.3f, 0.8f, i / (count - 1f));
            Part(joints[i], LowPolyMeshes.Segment(), "Visual", Vector3.zero, Vector3.zero, new Vector3(width, length * 1.06f, width), flesh);

            // Ventosas en la cara que ve el jugador (-Z)
            for (int k = 0; k < 2; k++)
                Part(joints[i], LowPolyMeshes.Sphere(), "Sucker", new Vector3(0f, length * (0.28f + 0.5f * k), -width * 0.42f),
                    Vector3.zero, new Vector3(width * 0.36f, width * 0.36f, 0.3f), sucker);

            // Un collider por eslabón. Todos cuentan como uno solo: el del Rigidbody de la raíz.
            var col = joints[i].gameObject.AddComponent<CapsuleCollider>();
            col.center = Vector3.up * (length * 0.5f);
            col.radius = width * 0.45f;
            col.height = length + width * 0.6f;
            parent = joints[i];
        }
        Part(parent, LowPolyMeshes.Cone(), "Tip", Vector3.up * length, Vector3.zero, new Vector3(0.7f, 1.5f, 0.7f), Unlit("Danger", Danger));

        Kinematic(go);
        go.AddComponent<ContactDamage>().damage = 30;
        var tentacle = go.AddComponent<ObstacleTentacle>();
        tentacle.root = chain;
        tentacle.joints = joints;
        tentacle.riseEffect = Burst("FX_SandBurst", Sand, 60, 12f, 0.7f, 1.2f);
        Save(go);
    }

    static void BuildVent()
    {
        if (TryLoad("ObstacleVent", out _)) return;
        const float mouthY = 2.2f;
        const float columnHeight = 12f;
        var cylinder = LowPolyMeshes.Cylinder();
        var calm = Unlit("Obstacle_VentCalm", Ember);

        var go = new GameObject("ObstacleVent");
        var ground = Ground(go);
        Part(ground, LowPolyMeshes.Mound(), "Vent", new Vector3(0f, -0.2f, 0f), Vector3.zero, new Vector3(6f, mouthY + 0.2f, 6f), Lit("Obstacle_Rock", Rock));
        var mouth = Part(ground, cylinder, "Mouth", new Vector3(0f, mouthY - 0.1f, 0f), Vector3.zero, new Vector3(2.6f, 0.3f, 2.6f), calm);

        var column = Empty(ground, "Column", new Vector3(0f, mouthY, 0f));
        Part(column, cylinder, "Core", Vector3.zero, Vector3.zero, new Vector3(1.4f, columnHeight, 1.4f), Unlit("Obstacle_LavaCore", LavaCore));
        Part(column, cylinder, "Outer", Vector3.zero, Vector3.zero, new Vector3(2.5f, columnHeight, 2.5f), Transparent("Obstacle_Lava", new Color(Lava.r, Lava.g, Lava.b, 0.6f)));
        Part(column, LowPolyMeshes.Sphere(), "Crown", new Vector3(0f, columnHeight, 0f), Vector3.zero, new Vector3(3.2f, 1.6f, 3.2f), Unlit("Obstacle_LavaCrown", Lava));
        var col = column.gameObject.AddComponent<CapsuleCollider>();
        col.isTrigger = true; // es un fluido: el láser lo atraviesa, pero a la nave le hace daño
        col.center = Vector3.up * (columnHeight * 0.5f);
        col.height = columnHeight;
        col.radius = 1.15f;
        column.gameObject.SetActive(false);

        Kinematic(go);
        go.AddComponent<ContactDamage>().damage = 30;
        var vent = go.AddComponent<ObstacleVent>();
        vent.column = column;
        vent.mouth = mouth;
        vent.calmMaterial = calm;
        vent.warningMaterial = Unlit("Danger", Danger);
        vent.bubbles = Fountain(ground, "Bubbles", mouthY, 30f, 5f, 0.4f, 1.4f, Unlit("FX_VentBubbles", Amber));
        vent.embers = Fountain(ground, "Embers", mouthY, 60f, 16f, 0.5f, 0.9f, Unlit("FX_VentEmbers", Lava));
        Save(go);
    }

    // ==================== partículas ====================

    // Estallido de cubitos que se borra solo. Con 'local' acompaña a su padre (efectos en la nave).
    static GameObject Burst(string name, Color color, int count, float speed, float size, float life, bool local = false)
    {
        if (TryLoad(name, out var existing)) return existing;

        var go = new GameObject(name);
        var particles = Particles(go, speed, size, life, Unlit(name, color));
        var main = particles.main;
        main.duration = life;
        main.loop = false;
        main.stopAction = ParticleSystemStopAction.Destroy;
        main.simulationSpace = local ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;

        var emission = particles.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = size;
        return Save(go);
    }

    // Surtidor continuo hacia arriba. No arranca solo: lo enciende y apaga el script.
    static ParticleSystem Fountain(Transform parent, string name, float y, float rate, float speed, float size, float life, Material mat)
    {
        var go = Empty(parent, name, new Vector3(0f, y, 0f)).gameObject;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // el cono de emisión mira a +Z
        var particles = Particles(go, speed, size, life, mat);
        var main = particles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = particles.emission;
        emission.rateOverTime = rate;

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 1f;
        return particles;
    }

    static ParticleSystem Particles(GameObject go, float speed, float size, float life, Material mat)
    {
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particles.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.5f, life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.4f, size);
        main.startRotation3D = true;
        main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        // Encogen hasta desaparecer, en lugar de apagarse de golpe
        var sizeOverLife = particles.sizeOverLifetime;
        sizeOverLife.enabled = true;
        sizeOverLife.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));

        // El agua las frena
        var limit = particles.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = speed * 0.25f;
        limit.dampen = 0.1f;

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        renderer.sharedMaterial = mat;
        return particles;
    }

    // ==================== utilidades ====================

    static Transform Empty(Transform parent, string name, Vector3 pos)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = pos;
        return t;
    }

    static Renderer Part(Transform parent, Mesh mesh, string name, Vector3 pos, Vector3 euler, Vector3 scale, Material mat)
    {
        var t = Empty(parent, name, pos);
        t.localRotation = Quaternion.Euler(euler);
        t.localScale = scale;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        return renderer;
    }

    static void Kinematic(GameObject go)
    {
        var body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    static bool TryLoad(string name, out GameObject prefab)
    {
        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + name + ".prefab");
        return prefab != null;
    }

    static GameObject Save(GameObject go)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, Prefabs + "/" + go.name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    // glow: parte del color que se ve aunque no le dé la luz. La luz del nivel es azul y apaga los
    // tonos cálidos; con un poco de emisión se distinguen y parecen bioluminiscentes.
    static Material Lit(string name, Color color, float glow = 0f) => GetMaterial(name, color, "Universal Render Pipeline/Lit", false, glow);
    static Material Unlit(string name, Color color) => GetMaterial(name, color, "Universal Render Pipeline/Unlit", false);
    static Material Transparent(string name, Color color) => GetMaterial(name, color, "Universal Render Pipeline/Unlit", true);

    static Material GetMaterial(string name, Color color, string shader, bool transparent, float glow = 0f)
    {
        string path = Materials + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        mat = new Material(Shader.Find(shader));
        mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.2f);
        if (transparent) MakeTransparent(mat);
        if (glow > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            // Sin esta marca, URP da el material por no emisivo y quita la palabra clave al guardarlo
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            mat.SetColor("_EmissionColor", color * glow);
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    // Lo mismo que hace el Inspector al poner Surface Type = Transparent: mezclar con lo que
    // hay detrás según el alfa, no escribir en el Z-buffer y dibujarse después de lo opaco.
    static void MakeTransparent(Material mat)
    {
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
    }
}
