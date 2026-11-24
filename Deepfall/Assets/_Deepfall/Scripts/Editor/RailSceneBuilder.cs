using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Herramienta de EDITOR (no forma parte del juego): añade el menú
// "Deepfall → Crear escena del raíl" que monta la escena de prueba del raíl.
// Al estar dentro de una carpeta llamada "Editor", Unity no la incluye en la build.
public static class RailSceneBuilder
{
    const string Root = "Assets/_Deepfall";
    const string ScenePath = Root + "/Scenes/Level01.unity";
    const string MaterialsPath = Root + "/Materials";

    // Paleta submarina provisional
    static readonly Color WaterColor = new Color(0.02f, 0.16f, 0.24f);
    static readonly Color AmbientColor = new Color(0.10f, 0.28f, 0.35f);
    static readonly Color HullColor = new Color(0.95f, 0.65f, 0.15f);
    static readonly Color CockpitColor = new Color(0.30f, 0.95f, 0.90f);
    static readonly Color SandColor = new Color(0.55f, 0.50f, 0.38f);
    static readonly Color RockColor = new Color(0.20f, 0.24f, 0.30f);

    [MenuItem("Deepfall/Crear escena del raíl")]
    public static void Build()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
            !EditorUtility.DisplayDialog("Deepfall",
                "La escena " + ScenePath + " ya existe. ¿Sobrescribirla?", "Sí", "Cancelar"))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        EnsureFolder(Root, "Scenes");
        EnsureFolder(Root, "Materials");

        // Escena nueva con la cámara y la luz por defecto
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        SetupEnvironment();

        // --- Rail: objeto vacío que avanza. Cámara y nave son hijos suyos ---
        var rail = new GameObject("Rail");
        rail.AddComponent<RailMover>();

        var cam = Object.FindAnyObjectByType<Camera>();
        cam.transform.SetParent(rail.transform);
        cam.transform.localPosition = new Vector3(0f, 1.5f, -10f);
        cam.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = WaterColor;
        cam.farClipPlane = 300f;

        var ship = BuildShip();
        ship.transform.SetParent(rail.transform);
        ship.transform.localPosition = Vector3.zero;

        BuildSeabed();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuild(ScenePath);
        Selection.activeGameObject = rail;
        Debug.Log("Deepfall: escena creada en " + ScenePath + ". Dale a Play y muévete con WASD.");
    }

    // Niebla, luz ambiental y luz direccional: lo que hace que "parezca" agua.
    static void SetupEnvironment()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = AmbientColor;

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = WaterColor;
        RenderSettings.fogDensity = 0.025f;

        var light = Object.FindAnyObjectByType<Light>();
        light.color = new Color(0.55f, 0.85f, 1f);
        light.intensity = 1.2f;
        light.transform.rotation = Quaternion.Euler(70f, -20f, 0f);
    }

    // Nave provisional hecha con primitivas. Se sustituirá por el modelo low-poly.
    static GameObject BuildShip()
    {
        var hull = GetMaterial("Ship_Hull", HullColor);
        var cockpit = GetMaterial("Ship_Cockpit", CockpitColor);

        // PlayerShip: se mueve en X/Y (PlayerShipController) y apunta al ratón (ShipAim)
        var ship = new GameObject("PlayerShip");
        var controller = ship.AddComponent<PlayerShipController>();
        ship.AddComponent<ShipAim>();
        // Un único collider en la raíz, para las colisiones que vendrán más adelante
        var col = ship.AddComponent<BoxCollider>();
        col.size = new Vector3(3f, 0.8f, 2.6f);

        // Model: solo la parte visual. Se inclina (y más adelante hará el barrel roll)
        // sin interferir con la rotación de apuntado de su padre.
        var model = new GameObject("Model");
        model.transform.SetParent(ship.transform, false);
        controller.model = model.transform;

        AddPart(model, PrimitiveType.Capsule, "Body", new Vector3(0f, 0f, 0f), new Vector3(90f, 0f, 0f), new Vector3(0.8f, 1.3f, 0.8f), hull, false);
        AddPart(model, PrimitiveType.Sphere, "Cockpit", new Vector3(0f, 0.25f, 0.45f), Vector3.zero, new Vector3(0.5f, 0.4f, 0.8f), cockpit, false);
        AddPart(model, PrimitiveType.Cube, "Fins", new Vector3(0f, 0f, -0.3f), Vector3.zero, new Vector3(3f, 0.1f, 0.8f), hull, false);
        AddPart(model, PrimitiveType.Cube, "TailFin", new Vector3(0f, 0.4f, -1f), Vector3.zero, new Vector3(0.1f, 0.7f, 0.5f), hull, false);
        return ship;
    }

    // Fondo marino largo con rocas a los lados, para que se note que avanzamos.
    static void BuildSeabed()
    {
        var sand = GetMaterial("Seabed_Sand", SandColor);
        var rockMat = GetMaterial("Seabed_Rock", RockColor);

        var seabed = new GameObject("Seabed");

        // Un Plane mide 10x10 unidades: escala (8, 1, 110) = 80 x 1100
        var floor = AddPart(seabed, PrimitiveType.Plane, "Floor", new Vector3(0f, -8f, 500f), Vector3.zero, new Vector3(8f, 1f, 110f), sand);
        floor.isStatic = true;

        // Semilla fija: las rocas salen siempre en el mismo sitio (nivel fijo)
        var rng = new System.Random(42);
        var rocks = new GameObject("Rocks");
        rocks.transform.SetParent(seabed.transform);
        for (int i = 0; i < 160; i++)
        {
            float side = rng.Next(2) == 0 ? -1f : 1f;
            float x = side * Range(rng, 12f, 35f);   // fuera del espacio de la nave (±8)
            float z = Range(rng, 0f, 1050f);
            float height = Range(rng, 2f, 14f);
            float width = Range(rng, 2f, 6f);
            var rock = AddPart(rocks, PrimitiveType.Cube, "Rock_" + i,
                new Vector3(x, -8f + height * 0.5f, z),
                new Vector3(Range(rng, -10f, 10f), Range(rng, 0f, 360f), Range(rng, -10f, 10f)),
                new Vector3(width, height, width), rockMat);
            rock.isStatic = true;
        }
    }

    // ---------- utilidades ----------

    static GameObject AddPart(GameObject parent, PrimitiveType type, string name,
        Vector3 localPos, Vector3 localEuler, Vector3 scale, Material mat, bool keepCollider = true)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent.transform);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(localEuler);
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        // Las piezas de la nave no llevan collider propio (lo lleva la raíz)
        if (!keepCollider)
            Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static Material GetMaterial(string name, Color color)
    {
        string path = MaterialsPath + "/" + name + ".mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", 0.2f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static float Range(System.Random rng, float min, float max) =>
        min + (float)rng.NextDouble() * (max - min);

    static void EnsureFolder(string parent, string child)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + child))
            AssetDatabase.CreateFolder(parent, child);
    }

    static void AddSceneToBuild(string path)
    {
        var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (scenes.Exists(s => s.path == path)) return;
        scenes.Insert(0, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
