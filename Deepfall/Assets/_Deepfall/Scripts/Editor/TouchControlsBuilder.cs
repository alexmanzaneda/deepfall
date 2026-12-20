using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using static UiBuilder;

// Herramienta de EDITOR: menú "Deepfall → Montar controles táctiles".
// Añade al HUD de Level01 los joysticks y botones para móvil (objeto "TouchControls").
// "Montar todo" también los crea, al rehacer el HUD. Se puede ejecutar las veces que haga falta:
// borra los controles anteriores y los vuelve a crear.
//
// Medidas en píxeles de una pantalla de 1920×1080, como el resto del HUD.
public static class TouchControlsBuilder
{
    static readonly Color Cyan = new Color(0.45f, 1f, 0.95f);
    static readonly Color Orange = new Color(1f, 0.62f, 0.18f);
    static readonly Color Glass = new Color(0.01f, 0.07f, 0.11f, 0.6f);

    // Zonas donde se puede apoyar el dedo para cada joystick (desde su esquina inferior)
    static readonly Vector2 ZoneSize = new Vector2(820, 620);
    const float RingSize = 240f, KnobSize = 110f, Radius = 110f;
    const float ButtonSize = 150f, PauseSize = 96f;

    [MenuItem("Deepfall/Montar controles táctiles")]
    public static void BuildInLevel()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(GameBaseBuilder.ScenePath(SceneNames.Level), OpenSceneMode.Single);
        var hud = Object.FindAnyObjectByType<HUD>();
        Build(hud.transform);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Deepfall: controles táctiles montados.");
    }

    // Casilla del menú: cuando está marcada, los controles se ven al dar a Play en el editor
    // y el ratón hace de dedo (solo uno: para probar dos dedos a la vez hace falta un móvil).
    [MenuItem("Deepfall/Simular controles táctiles")]
    static void ToggleSimulation() =>
        EditorPrefs.SetBool(TouchControls.SimulatePref, !EditorPrefs.GetBool(TouchControls.SimulatePref));

    [MenuItem("Deepfall/Simular controles táctiles", true)]
    static bool ToggleSimulationCheck()
    {
        Menu.SetChecked("Deepfall/Simular controles táctiles", EditorPrefs.GetBool(TouchControls.SimulatePref));
        return true;
    }

    internal static void Build(Transform hudRoot)
    {
        var old = hudRoot.Find("TouchControls");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        var root = CreateRect(hudRoot, "TouchControls", Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(root);
        // Los controles van antes que los paneles de pausa y fin de partida: así quedan debajo
        root.SetSiblingIndex(hudRoot.Find("PausePanel")?.GetSiblingIndex() ?? 0);

        var touch = root.gameObject.AddComponent<TouchControls>();
        touch.controlPanel = (RectTransform)hudRoot.Find("ControlPanel");
        touch.depthPlate = (RectTransform)hudRoot.Find("DepthPlate");

        // Se guarda apagado: lo enciende TouchControls solo si el juego corre en un móvil
        var controls = CreateRect(root, "Gameplay", Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(controls);
        touch.gameplayControls = controls.gameObject;

        // Izquierda: mover. Derecha: apuntar y, al desplazarlo, disparar.
        CreateStick(controls, "MoveStick", "<Gamepad>/leftStick", Vector2.zero, new Vector2(300, 260), Cyan);
        CreateStick(controls, "AimStick", "<Gamepad>/rightStick", new Vector2(1f, 0f), new Vector2(-430, 260), Orange);

        // Botones a la derecha del joystick de apuntar, al alcance del pulgar
        CreateButton(controls, "RollButton", "ROLL", "<Gamepad>/buttonSouth", new Vector2(1f, 0f), new Vector2(-48, 330), ButtonSize, Cyan);
        CreateButton(controls, "BombButton", "BOMB", "<Gamepad>/buttonEast", new Vector2(1f, 0f), new Vector2(-48, 140), ButtonSize, Orange);

        // Pausa arriba a la derecha, lejos de los pulgares para no pulsarla sin querer
        CreateButton(controls, "PauseButton", "II", "<Gamepad>/start", Vector2.one, new Vector2(-32, -32), PauseSize, Cyan);

        controls.gameObject.SetActive(false);
    }

    // La zona es invisible pero recibe los toques (una Image transparente con raycastTarget).
    // La base tiene el mismo ancla que el pivote de la zona: ver TouchStick.LocalPoint.
    static void CreateStick(Transform parent, string name, string control, Vector2 corner, Vector2 rest, Color color)
    {
        var zone = CreateImage(parent, name, Color.clear, corner, Vector2.zero, ZoneSize);
        zone.raycastTarget = true;

        var ring = CreatePanel(zone.transform, "Ring", Glass, RingSize * 0.29f, 3f, corner, rest, Vector2.one * RingSize);
        ring.borderColor = color;
        ring.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        ring.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

        var center = new Vector2(0.5f, 0.5f);
        var knob = CreatePanel(ring.transform, "Knob", new Color(color.r, color.g, color.b, 0.55f), KnobSize * 0.29f, 2f,
            center, Vector2.zero, Vector2.one * KnobSize);
        knob.borderColor = color;

        var stick = zone.gameObject.AddComponent<TouchStick>();
        stick.controlPath = control;
        stick.ring = ring.rectTransform;
        stick.knob = knob.rectTransform;
        stick.radius = Radius;
    }

    // Octógono de cristal con el borde del color del botón, como los mandos del HUD.
    static void CreateButton(Transform parent, string name, string label, string control, Vector2 corner, Vector2 pos,
        float size, Color color)
    {
        var panel = CreatePanel(parent, name, Glass, size * 0.29f, 3f, corner, pos, Vector2.one * size);
        panel.borderColor = color;
        panel.raycastTarget = true;
        // Encoge hacia su centro al pulsarlo, no hacia la esquina de la pantalla
        var rect = panel.rectTransform;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = pos + new Vector2(corner.x > 0.5f ? -size : size, corner.y > 0.5f ? -size : size) * 0.5f;

        CreateText(panel.transform, "Label", label, Mathf.RoundToInt(size * 0.24f), TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size, color);

        panel.gameObject.AddComponent<CanvasGroup>();
        panel.gameObject.AddComponent<TouchButton>().controlPath = control;
    }
}
