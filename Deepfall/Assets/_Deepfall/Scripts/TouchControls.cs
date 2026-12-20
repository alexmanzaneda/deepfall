using UnityEngine;

// Controles en pantalla para móvil: dos joysticks (mover y apuntar/disparar) y los botones de
// barrel roll, bomba y pausa. Solo se ven en un móvil, o en el editor si se activa el menú
// "Deepfall → Simular controles táctiles".
//
// En modo táctil, además, el panel del escudo sube debajo de la placa de profundidad, porque
// abajo a la izquierda está el joystick de movimiento.
public class TouchControls : MonoBehaviour
{
    [Tooltip("Objeto con los joysticks y los botones de la partida")]
    public GameObject gameplayControls;

    [Tooltip("Panel del HUD con el escudo, las vidas y las bombas")]
    public RectTransform controlPanel;

    [Tooltip("Placa de profundidad: el panel se coloca justo debajo")]
    public RectTransform depthPlate;

    [Tooltip("Separación entre la placa de profundidad y el panel")]
    public float panelGap = 16f;

    public const string SimulatePref = "Deepfall.SimulateTouch";

    // Application.isMobilePlatform también es true en el navegador de un móvil.
#if UNITY_EDITOR
    public static bool Enabled => Application.isMobilePlatform || UnityEditor.EditorPrefs.GetBool(SimulatePref);
#else
    public static bool Enabled => Application.isMobilePlatform;
#endif

    bool on;

    void Awake()
    {
        on = Enabled;
        ShipInput.SetTouchMode(on);
        gameplayControls.SetActive(on);
        if (on) MoveControlPanel();
    }

    void Update()
    {
        if (!on) return;
        // En la pausa, el game over o la victoria se usan los botones del menú: los mandos sobran
        gameplayControls.SetActive(GameManager.IsPlaying);
#if UNITY_EDITOR
        Cursor.visible = true; // simulando en el editor, el ratón hace de dedo y tiene que verse
#endif
    }

    // Placa de profundidad arriba a la izquierda y, debajo, el panel del escudo.
    // Ancla y pivote en la esquina superior izquierda: la posición se mide desde ahí.
    void MoveControlPanel()
    {
        if (controlPanel == null || depthPlate == null) return;
        Vector2 topLeft = new Vector2(0f, 1f);
        controlPanel.anchorMin = controlPanel.anchorMax = controlPanel.pivot = topLeft;
        controlPanel.anchoredPosition = new Vector2(depthPlate.anchoredPosition.x,
            depthPlate.anchoredPosition.y - depthPlate.sizeDelta.y - panelGap);
    }
}
