using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Herramienta de EDITOR: menú "Deepfall → Montar boss".
// Fabrica la serpiente abisal: mallas, materiales, efectos, proyectil y el prefab Boss.prefab.
// Se puede ejecutar las veces que haga falta: rehace el contenido del prefab sin perder su
// identidad, así que el nivel que ya lo usa se actualiza solo.
// OJO: lo que se cambie a mano en las piezas de Boss.prefab se pierde al volver a ejecutarlo.
// Lo que sí se conserva son los valores del componente Boss (fases, velocidades, sonidos...).
// La vida y la forma del cuerpo se cambian aquí abajo y se vuelve a ejecutar el menú.
public static class BossBuilder
{
    const string Root = "Assets/_Deepfall";
    const string Materials = Root + "/Materials";
    const string Meshes = Root + "/Meshes";
    const string Prefabs = Root + "/Prefabs";
    const string PrefabPath = Prefabs + "/Boss.prefab";

    const int SegmentCount = 20;
    const int CoreHealth = 230;

    // Tamaño general. Agranda las piezas y, en la misma proporción, la separación entre ellas
    const float Scale = 1.3f;
    const int BodyDamage = 30;

    static readonly Color HullColor = new Color(0.58f, 0.22f, 0.52f);
    static readonly Color PlateColor = new Color(0.30f, 0.12f, 0.36f);
    static readonly Color BellyColor = new Color(0.95f, 0.62f, 0.80f);
    static readonly Color BoneColor = new Color(0.92f, 0.88f, 0.74f);
    static readonly Color GlowBase = new Color(0.1f, 1.5f, 1.7f);
    static readonly Color CoreColor = new Color(1.7f, 0.62f, 0.05f);
    static readonly Color BulletColor = new Color(0.55f, 1.6f, 0.15f); // veneno: verde para no confundirlo con el núcleo
    static readonly Color FlashColor = new Color(1.8f, 1.5f, 0.9f);
    static readonly Color LaneColor = new Color(1.6f, 0.12f, 0.12f, 0.18f);

    static Material hull, plate, belly, bone, glow, coreMat;

    [MenuItem("Deepfall/Montar boss")]
    public static void Build()
    {
        EnsureFolder(Root, "Meshes");

        hull = GetMaterial("Boss_Body", HullColor, true);
        plate = GetMaterial("Boss_Plate", PlateColor, true);
        belly = GetMaterial("Boss_Belly", BellyColor, true);
        bone = GetMaterial("Boss_Bone", BoneColor, true);
        glow = GetMaterial("Boss_Glow", GlowBase, false);
        coreMat = GetMaterial("Boss_Core", CoreColor, false);

        var impact = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/FX_Impact.prefab");
        var plateFx = EffectPrefab("FX_BossPlate", 8, 4, 8f, 0.7f, 0.8f);
        var segmentFx = EffectPrefab("FX_BossSegment", 22, 16, 20f, 1.5f, 1.2f);
        var headFx = EffectPrefab("FX_BossHead", 90, 55, 40f, 2.2f, 2f);
        var bullet = BulletPrefab(impact);

        // Si el prefab existe lo editamos por dentro en vez de crearlo de nuevo: Level01 apunta
        // a su componente Boss y perdería la referencia.
        bool exists = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
        var root = exists ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("Boss");
        Clear(root);
        BuildBoss(root, bullet, plateFx, segmentFx, headFx);
        PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);

        if (exists) PrefabUtility.UnloadPrefabContents(root);
        else Object.DestroyImmediate(root);

        AssetDatabase.SaveAssets();
        Debug.Log("Deepfall: boss montado en " + PrefabPath);
    }

    // Quita lo anterior, incluido lo que el boss provisional llevaba en la raíz.
    static void Clear(GameObject root)
    {
        for (int i = root.transform.childCount - 1; i >= 0; i--)
            Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

        Remove<HitFlash>(root); // antes que Health, porque lo necesita
        Remove<Health>(root);
        Remove<Collider>(root);
        Remove<Rigidbody>(root);
    }

    // ==================== boss ====================

    static void BuildBoss(GameObject root, EnemyBullet bullet, GameObject plateFx, GameObject segmentFx, GameObject headFx)
    {
        // Un solo ContactDamage en la raíz vale para todo: la nave lo busca en los padres
        // del collider que la ha tocado.
        GetOrAdd<ContactDamage>(root).damage = BodyDamage;

        var audio = GetOrAdd<AudioSource>(root);
        audio.playOnAwake = false;
        audio.spatialBlend = 0f; // 2D: se oye igual esté donde esté la serpiente

        var serpent = Child(root.transform, "Serpent", Vector3.zero);
        var body = serpent.AddComponent<SerpentBody>();
        body.spacing *= Scale;

        BuildHead(serpent.transform, body, segmentFx);

        body.segments = new SerpentSegment[SegmentCount];
        for (int i = 0; i < SegmentCount; i++)
        {
            // Postura de exposición para la vista Scene; en la partida la calcula SerpentBody
            var segment = BuildSegment(serpent.transform, i);
            segment.transform.localPosition = new Vector3(Mathf.Sin(i * 0.5f) * 3f, 0f, (i + 1) * body.spacing);
            segment.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            body.segments[i] = segment;
        }

        var lane = Child(root.transform, "ChargeLane", Vector3.zero);
        AddMesh(lane, TubeMesh("Boss_Lane"), LaneMaterial());
        lane.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var boss = GetOrAdd<Boss>(root);
        boss.body = body;
        boss.core = body.core.GetComponent<Health>();
        boss.bulletPrefab = bullet;
        boss.chargeLane = lane.transform;
        boss.plateEffect = plateFx;
        boss.segmentEffect = segmentFx;
        boss.headEffect = headFx;
        boss.audioSource = audio;
    }

    // Grosor del cuerpo: cuello fino, máximo al 25 % y afinándose hasta la cola.
    static float RadiusAt(int index)
    {
        float t = index / (SegmentCount - 1f);
        return t < 0.25f
            ? Mathf.SmoothStep(1.35f, 1.95f, t / 0.25f)
            : Mathf.Lerp(1.95f, 0.45f, Mathf.Pow((t - 0.25f) / 0.75f, 1.3f));
    }

    static SerpentSegment BuildSegment(Transform parent, int index)
    {
        float radius = RadiusAt(index);
        var go = Child(parent, "Segment_" + index.ToString("00"), Vector3.zero);
        var segment = go.AddComponent<SerpentSegment>();
        var glowParts = new List<Renderer>();
        var armorParts = new List<Renderer>();

        // Todo lo visual cuelga de un hijo escalado al grosor. La Z no se escala, para que
        // cada pieza siga solapándose con la siguiente.
        var model = Child(go.transform, "Model", Vector3.zero).transform;
        model.localScale = new Vector3(radius, radius, 1f);

        // Cono truncado que se abre hacia atrás: al solaparse parecen escamas
        armorParts.Add(Part(model, "Hull", HullMesh(), hull, Vector3.zero));
        Part(model, "Belly", BellyMesh(), belly, Vector3.zero);

        // Debajo de la placa hay una franja brillante que solo se ve cuando la placa salta
        glowParts.Add(Part(model, "Inside", SpineGlowMesh(), glow, new Vector3(0f, 0.93f, 0f)));
        var plateRenderer = Part(model, "Plate", PlateMesh(), plate, new Vector3(0f, 0.85f, 0f));
        armorParts.Add(plateRenderer);
        segment.plate = plateRenderer.gameObject;

        Part(model, "Fin", DorsalFinMesh(), hull, new Vector3(0f, 0.9f, 0f));

        for (int side = -1; side <= 1; side += 2)
        {
            glowParts.Add(Part(model, "Spot", DiamondMesh(), glow, new Vector3(side * 0.88f, 0.28f, 0.1f),
                Vector3.zero, new Vector3(0.16f, 0.26f, 0.6f)));
            glowParts.Add(Part(model, "SpotLow", DiamondMesh(), glow, new Vector3(side * 0.90f, -0.22f, -0.5f),
                Vector3.zero, new Vector3(0.12f, 0.15f, 0.3f)));
        }

        // Aletas: dan silueta al cuerpo cuando se ve de lado
        if (index == 3) SideFins(model, 1.7f, glowParts);
        if (index == 9) SideFins(model, 1.2f, glowParts);
        if (index == SegmentCount - 1) TailFins(model, glowParts);

        go.transform.localScale = Vector3.one * Scale; // también agranda el collider
        go.AddComponent<SphereCollider>().radius = radius * 0.95f;
        Kinematic(go);

        segment.glowParts = glowParts.ToArray();
        segment.armorParts = armorParts.ToArray();
        return segment;
    }

    static void SideFins(Transform model, float size, List<Renderer> glowParts)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var euler = new Vector3(0f, 0f, side * -100f);
            Part(model, "SideFin", FinMesh("Boss_SideFin", 2.4f, 1.5f, 1.1f, 0.10f), hull, new Vector3(side * 0.8f, -0.1f, 0f), euler, Vector3.one * size);
            glowParts.Add(Part(model, "SideFinGlow", FinMesh("Boss_SideFinGlow", 1.7f, 0.7f, 1.0f, 0.16f), glow, new Vector3(side * 0.8f, -0.1f, 0f), euler, Vector3.one * size));
        }
    }

    static void TailFins(Transform model, List<Renderer> glowParts)
    {
        for (int side = -1; side <= 1; side += 2)
        {
            var euler = new Vector3(-35f, 0f, side > 0 ? 0f : 180f);
            Part(model, "TailFin", FinMesh("Boss_SideFin", 2.4f, 1.5f, 1.1f, 0.10f), hull, new Vector3(0f, 0f, -0.8f), euler, new Vector3(2f, 3.4f, 1.8f));
            glowParts.Add(Part(model, "TailFinGlow", FinMesh("Boss_SideFinGlow", 1.7f, 0.7f, 1.0f, 0.16f), glow, new Vector3(0f, 0f, -0.8f), euler, new Vector3(2f, 3.4f, 1.8f)));
        }
    }

    // La cabeza mira hacia +Z. Medidas en unidades del mundo: unas 6 de largo y 4,6 de ancho, antes de aplicar Scale.
    static void BuildHead(Transform parent, SerpentBody body, GameObject coreFx)
    {
        var go = Child(parent, "Head", Vector3.zero);
        go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
        go.transform.localScale = Vector3.one * Scale;
        var head = go.AddComponent<SerpentSegment>();
        var t = go.transform;
        var glowParts = new List<Renderer>();

        var skull = Part(t, "Skull", SkullMesh(), hull, Vector3.zero);
        var brow = Part(t, "Brow", BrowMesh(), plate, Vector3.zero);

        // Mandíbula: el pivote está en la bisagra, por eso al girarlo se abre la boca
        var jaw = Child(t, "Jaw", new Vector3(0f, -0.75f, -0.6f));
        var jawPart = Part(jaw.transform, "JawBone", JawMesh(), hull, Vector3.zero);
        glowParts.Add(Part(t, "Throat", SphereMesh(), glow, new Vector3(0f, -0.65f, 0.9f), Vector3.zero, new Vector3(1.05f, 0.45f, 1.3f)));

        // Dientes
        for (int i = 0; i < 4; i++)
        {
            float z = 1.1f + i * 0.72f;
            float x = Mathf.Lerp(1.45f, 0.55f, i / 3f);
            float size = i == 2 ? 1.5f : 1f;
            for (int side = -1; side <= 1; side += 2)
            {
                Part(t, "Tooth", SpikeMesh(), bone, new Vector3(side * x, -0.62f, z), new Vector3(180f, 0f, 0f), new Vector3(0.17f, 0.75f * size, 0.17f));
                Part(jaw.transform, "Tooth", SpikeMesh(), bone, new Vector3(side * (x - 0.15f), 0.15f, z + 0.35f), Vector3.zero, new Vector3(0.14f, 0.55f, 0.14f));
            }
        }

        // Dos pares de ojos rasgados
        for (int side = -1; side <= 1; side += 2)
        {
            glowParts.Add(Part(t, "Eye", DiamondMesh(), glow, new Vector3(side * 1.5f, 0.62f, 1.55f), new Vector3(0f, side * 30f, side * 25f), new Vector3(0.62f, 0.24f, 0.3f)));
            glowParts.Add(Part(t, "EyeSmall", DiamondMesh(), glow, new Vector3(side * 1.9f, 0.15f, 0.9f), new Vector3(0f, side * 45f, side * 25f), new Vector3(0.36f, 0.15f, 0.3f)));

            // Cuernos. El del otro lado es el mismo reflejado (escala X negativa)
            Part(t, "Horn", HornMesh(), bone, new Vector3(side * 1.45f, 1.0f, -0.8f), new Vector3(0f, 0f, side * -28f), new Vector3(side, 1f, 1f));
            Part(t, "CheekSpike", SpikeMesh(), plate, new Vector3(side * 2.0f, -0.35f, -0.6f), new Vector3(-50f, 0f, side * -80f), new Vector3(0.4f, 2.2f, 0.4f));
        }

        // Collar: espinas en abanico con una membrana brillante. Cada una gira desde su base,
        // y SerpentBody las inclina hacia atrás (cerrado) o hacia fuera (abierto).
        const int spines = 11;
        body.frill = new Transform[spines];
        for (int i = 0; i < spines; i++)
        {
            float angle = Mathf.Lerp(-135f, 135f, i / (spines - 1f));
            var pivot = Child(t, "Frill_" + i, Quaternion.Euler(0f, 0f, angle) * new Vector3(0f, 1.1f, 0f) + new Vector3(0f, 0f, -1.7f));
            pivot.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            float length = Mathf.Lerp(5.2f, 3.4f, Mathf.Abs(angle) / 135f);
            Part(pivot.transform, "Spine", SpikeMesh(), plate, Vector3.zero, Vector3.zero, new Vector3(0.24f, length, 0.24f));
            glowParts.Add(Part(pivot.transform, "Membrane", MembraneMesh(), glow, Vector3.zero, Vector3.zero, new Vector3(1f, length * 0.62f, 1f)));
            body.frill[i] = pivot.transform;
        }

        // Punto débil: es lo único naranja de la serpiente y va enmarcado por púas oscuras
        var core = Child(t, "Core", new Vector3(0f, 1.45f, 1.9f));
        Part(core.transform, "Sphere", SphereMesh(), coreMat, Vector3.zero, Vector3.zero, Vector3.one * 1.05f);
        for (int i = 0; i < 7; i++)
        {
            var rotation = Quaternion.Euler(0f, 0f, i * 360f / 7f);
            Part(t, "CoreClaw", SpikeMesh(), plate, new Vector3(0f, 1.45f, 1.5f) + rotation * Vector3.up * 1.0f,
                (rotation * Quaternion.Euler(40f, 0f, 0f)).eulerAngles, new Vector3(0.3f, 1.25f, 0.3f));
        }

        // Su collider es más grande que la esfera y cubre toda la cara: si se apunta a la
        // cabeza, se acierta. Es el ÚNICO collider por debajo de este Health.
        var coreCollider = core.AddComponent<SphereCollider>();
        coreCollider.center = new Vector3(0f, -0.7f, -0.5f);
        coreCollider.radius = 2f;
        var health = core.AddComponent<Health>();
        health.maxHealth = CoreHealth;
        health.deathEffect = coreFx;
        core.AddComponent<HitFlash>();

        // Parte de atrás del cráneo: coraza, como el resto del cuerpo
        var skullCollider = go.AddComponent<SphereCollider>();
        skullCollider.center = new Vector3(0f, 0f, -0.9f);
        skullCollider.radius = 1.8f;
        Kinematic(go);

        BuildBubbles(t);

        head.glowParts = glowParts.ToArray();
        head.armorParts = new[] { skull, brow, jawPart };
        body.head = head;
        body.jaw = jaw.transform;
        body.core = core.transform;
        body.mouth = Child(t, "Mouth", new Vector3(0f, -0.6f, 3.4f)).transform;
    }

    // Estela de burbujas que deja la cabeza. Se emiten por distancia recorrida, no por tiempo:
    // así salen muchas al embestir y casi ninguna al estar quieta, sin programar nada.
    static void BuildBubbles(Transform head)
    {
        var go = Child(head, "Bubbles", new Vector3(0f, 0f, -1f));
        var particles = go.AddComponent<ParticleSystem>();
        var main = particles.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.8f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.4f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = -0.15f; // suben
        main.maxParticles = 300;

        var emission = particles.emission;
        emission.rateOverTime = 3f;
        emission.rateOverDistance = 1.2f;

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 2f;
        MeshParticles(particles, SphereMesh(), GetMaterial("FX_Bubble", new Color(0.55f, 0.9f, 1f), false));
    }

    // ==================== proyectil y efectos ====================

    static EnemyBullet BulletPrefab(GameObject impact)
    {
        string path = Prefabs + "/BossBullet.prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing.GetComponent<EnemyBullet>();

        var go = new GameObject("BossBullet");
        Part(go.transform, "Visual", SphereMesh(), GetMaterial("BossBullet", BulletColor, false), Vector3.zero, Vector3.zero, new Vector3(0.5f, 0.5f, 0.85f));
        var col = go.AddComponent<SphereCollider>();
        col.isTrigger = true; // los rayos del jugador ignoran los triggers: no chocan entre ellos
        col.radius = 0.45f;
        Kinematic(go);
        go.GetComponent<Rigidbody>().interpolation = RigidbodyInterpolation.Interpolate;

        var damage = go.AddComponent<ContactDamage>();
        damage.damage = 10;
        damage.destroyOnHit = true;
        damage.hitEffect = impact;
        go.AddComponent<EnemyBullet>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab.GetComponent<EnemyBullet>();
    }

    // Explosión en tres capas: chispas brillantes, trozos de coraza más lentos y un fogonazo.
    static GameObject EffectPrefab(string name, int sparks, int chunks, float speed, float size, float life)
    {
        string path = Prefabs + "/" + name + ".prefab";
        var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (existing != null) return existing;

        var go = new GameObject(name);
        Burst(go, sparks, speed, size * 0.6f, life, DiamondMesh(), GetMaterial("FX_BossSpark", CoreColor, false));
        // Fogonazo: una sola esfera que crece y se apaga muy rápido. Es lo que da el "golpe"
        Flash(Child(go.transform, "Flash", Vector3.zero), size * 2.4f);
        Burst(Child(go.transform, "Chunks", Vector3.zero), chunks, speed * 0.6f, size, life, DiamondMesh(), hull);

        var main = go.GetComponent<ParticleSystem>().main;
        main.stopAction = ParticleSystemStopAction.Destroy; // se borra solo, con su hijo

        var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static void Burst(GameObject go, int count, float speed, float size, float life, Mesh mesh, Material material)
    {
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
        limit.dampen = 0.1f;

        MeshParticles(particles, mesh, material);
    }

    static void Flash(GameObject go, float size)
    {
        Burst(go, 1, 0f, size, 0.18f, SphereMesh(), GetMaterial("FX_BossFlash", FlashColor, false));
        var main = go.GetComponent<ParticleSystem>().main;
        main.startSize = size;
        main.startLifetime = 0.18f;
        var shape = go.GetComponent<ParticleSystem>().shape;
        shape.enabled = false; // justo en el centro
    }

    static void MeshParticles(ParticleSystem particles, Mesh mesh, Material material)
    {
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Mesh;
        renderer.mesh = mesh;
        renderer.sharedMaterial = material;
    }

    // ==================== mallas ====================
    // Casi todas salen del mismo método: una lista de anillos a lo largo de Z que se unen entre
    // sí (Loft). Un anillo de radio 0 es una punta.

    struct Ring
    {
        public float z, rx, ry, x, y;
        public Ring(float z, float rx, float ry, float y = 0f, float x = 0f)
        {
            this.z = z; this.rx = rx; this.ry = ry; this.x = x; this.y = y;
        }
    }

    // El borde de atrás (-1,5) es más ancho que el de delante: forma de escama
    static Mesh HullMesh() => Loft("Boss_Hull", 8,
        new Ring(-1.35f, 0.5f, 0.5f), new Ring(-1.6f, 1.06f, 1.06f), new Ring(-0.2f, 0.95f, 0.95f), new Ring(1.5f, 0.72f, 0.72f));

    static Mesh BellyMesh() => Loft("Boss_Belly", 8,
        new Ring(-1.5f, 0.68f, 0.72f, -0.40f), new Ring(0f, 0.62f, 0.68f, -0.36f), new Ring(1.5f, 0.45f, 0.48f, -0.30f));

    static Mesh PlateMesh() => Loft("Boss_PlateMesh", 6,
        new Ring(-1.9f, 0.55f, 0.16f, 0.22f), new Ring(-0.6f, 0.74f, 0.30f, 0.06f), new Ring(1.2f, 0.42f, 0.14f, -0.12f));

    static Mesh SpineGlowMesh() => Loft("Boss_SpineGlow", 4,
        new Ring(-1.4f, 0.22f, 0.10f, 0.10f), new Ring(0f, 0.50f, 0.16f), new Ring(1.2f, 0.18f, 0.06f, -0.15f));

    static Mesh SkullMesh() => Loft("Boss_Skull", 8,
        new Ring(-2.3f, 1.3f, 1.2f), new Ring(-0.9f, 2.25f, 1.55f, 0.15f), new Ring(0.9f, 2.0f, 1.15f, 0.15f),
        new Ring(2.6f, 1.25f, 0.65f, -0.10f), new Ring(3.8f, 0.7f, 0.32f, -0.25f));

    // Placa que cubre la parte alta del cráneo y la sube hacia el núcleo
    static Mesh BrowMesh() => Loft("Boss_Brow", 6,
        new Ring(-2.4f, 0.9f, 0.4f, 1.05f), new Ring(-0.6f, 1.6f, 0.65f, 1.25f), new Ring(1.2f, 1.3f, 0.5f, 0.85f), new Ring(3.5f, 0.35f, 0.16f, 0.05f));

    static Mesh JawMesh() => Loft("Boss_Jaw", 8,
        new Ring(-0.6f, 1.2f, 0.4f, -0.1f), new Ring(0.6f, 1.75f, 0.42f, -0.12f), new Ring(2.6f, 1.15f, 0.34f, -0.08f), new Ring(4.0f, 0.5f, 0.2f, 0.05f));

    static Mesh HornMesh() => Loft("Boss_Horn", 5,
        new Ring(-4.6f, 0f, 0f, 2.9f, 1.3f), new Ring(-3.2f, 0.18f, 0.18f, 1.7f, 1.2f), new Ring(-1.6f, 0.34f, 0.34f, 0.7f, 0.7f), new Ring(0.4f, 0.48f, 0.48f));

    static Mesh DiamondMesh() => Loft("Boss_Diamond", 4,
        new Ring(-1f, 0f, 0f), new Ring(0f, 1f, 1f), new Ring(1f, 0f, 0f));

    static Mesh SphereMesh()
    {
        var rings = new Ring[6];
        for (int i = 0; i < rings.Length; i++)
        {
            float angle = Mathf.PI * i / (rings.Length - 1);
            float radius = i == 0 || i == rings.Length - 1 ? 0f : Mathf.Sin(angle);
            rings[i] = new Ring(-Mathf.Cos(angle), radius, radius);
        }
        return Loft("Boss_Sphere", 9, rings);
    }

    // Tubo abierto de longitud y radio 1, que Boss estira hasta el tamaño de la embestida
    static Mesh TubeMesh(string name)
    {
        var builder = new MeshBuilder();
        builder.AddLoft(12, false, new Ring(0f, 1f, 1f), new Ring(1f, 1f, 1f));
        return builder.Save(name);
    }

    // Púa de altura 1 hacia +Y
    static Mesh SpikeMesh()
    {
        var builder = new MeshBuilder();
        builder.AddLoft(4, true, new Ring(0f, 1f, 1f), new Ring(1f, 0f, 0f));
        builder.Rotate(Quaternion.Euler(-90f, 0f, 0f));
        return builder.Save("Boss_Spike");
    }

    static Mesh DorsalFinMesh()
    {
        var builder = new MeshBuilder();
        builder.AddFin(new Vector2(-1.3f, 0f), new Vector2(0.7f, 0f), new Vector2(-1.7f, 1.0f), 0.12f);
        return builder.Save("Boss_DorsalFin");
    }

    // Aleta triangular: sale de la base hacia +Y y cae hacia atrás
    static Mesh FinMesh(string name, float height, float sweep, float halfBase, float thickness)
    {
        var builder = new MeshBuilder();
        builder.AddFin(new Vector2(-halfBase, 0f), new Vector2(halfBase, 0f), new Vector2(-sweep - halfBase * 0.5f, height), thickness);
        return builder.Save(name);
    }

    // Membrana entre dos espinas del collar: un triángulo tumbado en el plano XY
    static Mesh MembraneMesh()
    {
        var builder = new MeshBuilder();
        builder.AddFin(new Vector2(-0.12f, 0.05f), new Vector2(0.12f, 0.05f), new Vector2(0f, 1f), 0.05f);
        builder.AddFin(new Vector2(-0.62f, 0.95f), new Vector2(0.62f, 0.95f), new Vector2(0f, 0.15f), 0.05f);
        builder.Rotate(Quaternion.Euler(0f, 90f, 0f));
        return builder.Save("Boss_Membrane");
    }

    static Mesh Loft(string name, int sides, params Ring[] rings)
    {
        var builder = new MeshBuilder();
        builder.AddLoft(sides, true, rings);
        return builder.Save(name);
    }

    // Acumula triángulos sueltos. Los vértices no se comparten entre caras: así cada cara tiene
    // su propia normal y se ve plana, que es lo que da el aspecto low-poly.
    class MeshBuilder
    {
        readonly List<Vector3> vertices = new List<Vector3>();

        public void AddLoft(int sides, bool caps, params Ring[] rings)
        {
            for (int r = 0; r < rings.Length - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    Vector3 a = Point(rings[r], s, sides), b = Point(rings[r], s + 1, sides);
                    Vector3 c = Point(rings[r + 1], s, sides), d = Point(rings[r + 1], s + 1, sides);
                    Vector3 inside = (Center(rings[r]) + Center(rings[r + 1])) * 0.5f;
                    AddTriangle(a, b, d, inside);
                    AddTriangle(a, d, c, inside);
                }
            }
            if (!caps) return;
            AddCap(rings[0], sides, Center(rings[1]));
            AddCap(rings[rings.Length - 1], sides, Center(rings[rings.Length - 2]));
        }

        void AddCap(Ring ring, int sides, Vector3 inside)
        {
            for (int s = 0; s < sides; s++)
                AddTriangle(Center(ring), Point(ring, s, sides), Point(ring, s + 1, sides), inside);
        }

        // Triángulo en el plano YZ (x de cada Vector2 = Z) con algo de grosor en X
        public void AddFin(Vector2 a, Vector2 b, Vector2 c, float thickness)
        {
            Vector3 half = Vector3.right * thickness * 0.5f;
            Vector3 pa = new Vector3(0f, a.y, a.x), pb = new Vector3(0f, b.y, b.x), pc = new Vector3(0f, c.y, c.x);
            Vector3 inside = (pa + pb + pc) / 3f;
            AddTriangle(pa + half, pb + half, pc + half, inside);
            AddTriangle(pa - half, pb - half, pc - half, inside);
            AddEdge(pa, pb, half, inside);
            AddEdge(pb, pc, half, inside);
            AddEdge(pc, pa, half, inside);
        }

        void AddEdge(Vector3 from, Vector3 to, Vector3 half, Vector3 inside)
        {
            AddTriangle(from + half, to + half, to - half, inside);
            AddTriangle(from + half, to - half, from - half, inside);
        }

        // Unity solo dibuja la cara desde la que los vértices se ven en sentido horario.
        // En vez de vigilar el orden en cada llamada, damos un punto interior y lo corregimos.
        void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-10f) return; // sin área: pasa en las puntas
            bool inwards = Vector3.Dot(normal, (a + b + c) / 3f - inside) < 0f;
            vertices.Add(a);
            vertices.Add(inwards ? c : b);
            vertices.Add(inwards ? b : c);
        }

        public void Rotate(Quaternion rotation)
        {
            for (int i = 0; i < vertices.Count; i++) vertices[i] = rotation * vertices[i];
        }

        public Mesh Save(string name)
        {
            var triangles = new int[vertices.Count];
            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;

            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            // Si ya existe, la actualizamos por dentro para que nadie pierda la referencia
            string path = Meshes + "/" + name + ".asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            EditorUtility.CopySerialized(mesh, existing);
            Object.DestroyImmediate(mesh);
            return existing;
        }

        static Vector3 Center(Ring ring) => new Vector3(ring.x, ring.y, ring.z);

        static Vector3 Point(Ring ring, int side, int sides)
        {
            float angle = (side % sides + 0.5f) / sides * Mathf.PI * 2f;
            return Center(ring) + new Vector3(Mathf.Cos(angle) * ring.rx, Mathf.Sin(angle) * ring.ry, 0f);
        }
    }

    // ==================== utilidades ====================

    static GameObject Child(Transform parent, string name, Vector3 position)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = position;
        return go;
    }

    static Renderer Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position) =>
        Part(parent, name, mesh, material, position, Vector3.zero, Vector3.one);

    static Renderer Part(Transform parent, string name, Mesh mesh, Material material, Vector3 position, Vector3 euler, Vector3 scale)
    {
        var go = Child(parent, name, position);
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        return AddMesh(go, mesh, material);
    }

    static Renderer AddMesh(GameObject go, Mesh mesh, Material material)
    {
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    static void Kinematic(GameObject go)
    {
        var body = go.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
    }

    static Material GetMaterial(string name, Color color, bool lit)
    {
        string path = Materials + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/" + (lit ? "Lit" : "Unlit")));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        if (lit) mat.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    // Transparente y por las dos caras. Son las mismas opciones que "Surface Type: Transparent"
    // y "Render Face: Both" del Inspector, que por código hay que activar una a una.
    static Material LaneMaterial()
    {
        var mat = GetMaterial("Boss_Lane", LaneColor, false);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return mat;
    }

    static T GetOrAdd<T>(GameObject go) where T : Component =>
        go.TryGetComponent<T>(out var existing) ? existing : go.AddComponent<T>();

    static void Remove<T>(GameObject go) where T : Component
    {
        if (go.TryGetComponent<T>(out var component)) Object.DestroyImmediate(component);
    }

    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child))
            AssetDatabase.CreateFolder(parent, child);
    }
}
