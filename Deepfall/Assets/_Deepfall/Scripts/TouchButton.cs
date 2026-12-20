using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

// Botón táctil que imita un botón del mando (por ejemplo, <Gamepad>/buttonSouth).
// Funciona como TouchStick: al tocarlo manda 1 al mando virtual y al soltarlo, 0.
// Además se encoge y se ilumina mientras se pulsa, para que se note el toque.
public class TouchButton : OnScreenControl, IPointerDownHandler, IPointerUpHandler
{
    [InputControl(layout = "Button")]
    [SerializeField] string m_ControlPath;

    protected override string controlPathInternal
    {
        get => m_ControlPath;
        set => m_ControlPath = value;
    }

    [Tooltip("Tamaño mientras se pulsa, respecto al normal")]
    public float pressedScale = 0.9f;

    [Tooltip("Transparencia cuando no se pulsa")]
    [Range(0f, 1f)] public float idleAlpha = 0.6f;

    CanvasGroup group;
    int pointerId = NoPointer;

    const int NoPointer = int.MinValue;

    void Awake()
    {
        group = GetComponent<CanvasGroup>();
        SetPressed(false);
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (pointerId != NoPointer) return;
        pointerId = data.pointerId;
        SendValueToControl(1f);
        SetPressed(true);
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (data.pointerId == pointerId) Release();
    }

    protected override void OnDisable()
    {
        Release();
        base.OnDisable();
    }

    void Release()
    {
        pointerId = NoPointer;
        SendValueToControl(0f);
        SetPressed(false);
    }

    void SetPressed(bool pressed)
    {
        transform.localScale = Vector3.one * (pressed ? pressedScale : 1f);
        if (group != null) group.alpha = pressed ? 1f : idleAlpha;
    }
}
