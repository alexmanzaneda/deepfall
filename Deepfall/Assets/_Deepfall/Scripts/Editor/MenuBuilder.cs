using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UiBuilder;

// Monta las escenas del menú y de los créditos: el fondo marino en 3D y la interfaz encima.
// El menú está en el arrecife, cerca de la superficie, y los créditos en el abismo: el mismo
// descenso que hace el jugador. Lo llama GameBaseBuilder.
public static class MenuBuilder
{
    static readonly Color Foam = new Color(0.62f, 1f, 0.95f);
    static readonly Color Sand = new Color(1f, 0.93f, 0.62f);
    static readonly Vector2 Left = new Vector2(0f, 0.5f); // ancla: centro del borde izquierdo

    public static void Build()
    {
        BuildMenu();
        BuildCredits();
    }

    static void BuildMenu()
    {
        var scene = NewUnderwaterScene(false, new Vector3(4.3f, -3.3f, 10f), new Vector3(-6f, 232f, 8f), 1.5f, out var root);

        CreateTitle(root, "Title", "DEEPFALL", 225, TextAnchor.MiddleLeft, Left, new Vector2(110, 270), new Vector2(1300, 260), Foam, fall: 260f);
        CreateText(root, "Subtitle", "Desciende  ·  Dispara  ·  Sobrevive", 40, TextAnchor.MiddleLeft, Left, new Vector2(124, 115), new Vector2(1200, 60), Sand);

        var menu = root.gameObject.AddComponent<MainMenu>();
        menu.playButton = CreateButton(root, "Play", "Jugar", new Vector2(120, -20), Left);
        menu.creditsButton = CreateButton(root, "Credits", "Créditos", new Vector2(120, -125), Left);
        menu.quitButton = CreateButton(root, "Quit", "Salir", new Vector2(120, -230), Left);

        CreateText(root, "Help",
            "WASD mover  ·  Ratón apuntar  ·  Clic izquierdo láser  ·  Clic derecho bomba  ·  Espacio barrel roll  ·  Esc pausa",
            25, TextAnchor.LowerCenter, new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(1800, 40));

        EditorSceneManager.SaveScene(scene, GameBaseBuilder.ScenePath(SceneNames.Menu));
    }

    static void BuildCredits()
    {
        var scene = NewUnderwaterScene(true, new Vector3(5.6f, -2.8f, 13f), new Vector3(4f, 38f, -10f), 1.4f, out var root);

        CreateTitle(root, "Title", "CRÉDITOS", 150, TextAnchor.MiddleLeft, Left, new Vector2(110, 375), new Vector2(1300, 200), Foam, fall: 200f);

        float y = 250f;
        Entry(root, ref y, "Un juego de", "Álex Manzaneda", "(nombre de la compañera)");
        Entry(root, ref y, "Modelos, sonido, música y tipografía", "Propios, generados por código");
        Entry(root, ref y, "Inspirado en", "Star Fox 64 (Nintendo, 1997)");
        Entry(root, ref y, "Videojocs, curso 2026/27", "Facultat d'Informàtica de Barcelona · UPC");

        root.gameObject.AddComponent<CreditsScreen>().menuButton =
            CreateButton(root, "Menu", "Menú principal", new Vector2(120, -425), Left);

        EditorSceneManager.SaveScene(scene, GameBaseBuilder.ScenePath(SceneNames.Credits));
    }

    // Un apartado de los créditos: el papel en pequeño y debajo los nombres. 'y' baja para el siguiente.
    static void Entry(Transform root, ref float y, string role, params string[] names)
    {
        CreateText(root, "Role", role, 27, TextAnchor.MiddleLeft, Left, new Vector2(124, y), new Vector2(1100, 34), Sand);
        y -= 46f;
        foreach (string name in names)
        {
            CreateText(root, "Name", name, 42, TextAnchor.MiddleLeft, Left, new Vector2(124, y), new Vector2(1100, 50));
            y -= 54f;
        }
        y -= 26f;
    }

    static Scene NewUnderwaterScene(bool abyss, Vector3 shipPosition, Vector3 shipAngles, float shipScale, out Transform canvas)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // La cámara cuelga de un objeto vacío: él está quieto, con las burbujas, y ella se balancea
        var view = new GameObject("View").transform;
        view.position = new Vector3(0f, -3.4f, 0f);
        var cam = Object.FindAnyObjectByType<Camera>();
        cam.transform.SetParent(view, false);
        cam.transform.localPosition = Vector3.zero;
        cam.transform.localRotation = Quaternion.Euler(-3f, 0f, 0f);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.fieldOfView = 55f;
        var sway = cam.gameObject.AddComponent<Floater>();
        sway.move = new Vector3(0.35f, 0.15f, 0f);
        sway.turn = new Vector3(0.4f, 0.8f, 0.5f);
        sway.speed = 0.35f;

        LevelBuilder.BuildBackdrop(view, cam, Object.FindAnyObjectByType<Light>(), abyss);

        var ship = new GameObject("Ship");
        ship.transform.position = shipPosition;
        ship.transform.rotation = Quaternion.Euler(shipAngles);
        ship.transform.localScale = Vector3.one * shipScale;
        ship.AddComponent<Floater>();
        PrefabUtility.InstantiatePrefab(ShipBuilder.ModelPrefab(), ship.transform);
        ShipBuilder.AddEngineBubbles(ship.transform);
        if (abyss) ShipBuilder.AddHeadlight(ship.transform).intensity = 2500f;

        canvas = CreateCanvas("Canvas").transform;
        CreateEventSystem();
        return scene;
    }
}
