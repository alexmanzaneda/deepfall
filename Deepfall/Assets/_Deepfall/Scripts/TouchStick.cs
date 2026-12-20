using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.OnScreen;

// Joystick táctil "flotante": aparece donde se apoya el dedo, dentro de una zona de la pantalla.
// Es más cómodo que uno fijo, porque no hay que acertar en un círculo pequeño sin mirar.
//
// Hereda de OnScreenControl (del Input System): el valor que mandamos con SendValueToControl
// llega a un mando virtual, como si se moviera el stick de un mando de verdad. ShipInput lo lee
// igual que un mando físico y no necesita saber que es táctil.
//
// Los eventos de puntero (IPointerDownHandler...) los envía el EventSystem. Cada dedo tiene su
// pointerId: así un joystick no se confunde con el otro cuando se tocan los dos a la vez.
public class TouchStick : OnScreenControl, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    // [InputControl] hace que el Inspector muestre un selector de controles (por ejemplo,
    // <Gamepad>/leftStick). El layout Vector2 limita la lista a controles de dos ejes.
    [InputControl(layout = "Vector2")]
    [SerializeField] string m_ControlPath;

    protected override string controlPathInternal
    {
        get => m_ControlPath;
        set => m_ControlPath = value;
    }

    [Tooltip("Base del joystick. Se coloca donde se apoya el dedo")]
    public RectTransform ring;

    [Tooltip("Bola que sigue al dedo, hija de la base")]
    public RectTransform knob;

    [Tooltip("Hasta dónde se aleja la bola del centro, en unidades del canvas (1920×1080)")]
    public float radius = 110f;

    [Tooltip("Transparencia del joystick cuando no se toca: se ve dónde está, pero no estorba")]
    [Range(0f, 1f)] public float idleAlpha = 0.35f;

    CanvasGroup group;
    RectTransform zone;
    Vector2 restPosition;
    int pointerId = NoPointer;

    const int NoPointer = int.MinValue;

    void Awake()
    {
        zone = (RectTransform)transform;
        restPosition = ring.anchoredPosition;
        group = ring.GetComponent<CanvasGroup>();
        SetActiveLook(false);
    }

    public void OnPointerDown(PointerEventData data)
    {
        if (pointerId != NoPointer) return; // ya lo controla otro dedo
        pointerId = data.pointerId;
        ring.anchoredPosition = LocalPoint(data);
        knob.anchoredPosition = Vector2.zero;
        SendValueToControl(Vector2.zero);
        SetActiveLook(true);
    }

    public void OnDrag(PointerEventData data)
    {
        if (data.pointerId != pointerId) return;
        // Distancia del dedo al centro de la base, limitada al radio. Dividida por el radio
        // da un valor de -1 a 1 en cada eje, que es lo que mide un stick de verdad.
        Vector2 offset = Vector2.ClampMagnitude(LocalPoint(data) - ring.anchoredPosition, radius);
        knob.anchoredPosition = offset;
        SendValueToControl(offset / radius);
    }

    public void OnPointerUp(PointerEventData data)
    {
        if (data.pointerId == pointerId) Release();
    }

    // Si se oculta en mitad de un toque (pausa, muerte...), el stick vuelve al centro.
    // Si no, la nave seguiría moviéndose sola al volver.
    protected override void OnDisable()
    {
        Release();
        base.OnDisable();
    }

    void Release()
    {
        pointerId = NoPointer;
        if (ring == null) return;
        ring.anchoredPosition = restPosition;
        knob.anchoredPosition = Vector2.zero;
        SendValueToControl(Vector2.zero);
        SetActiveLook(false);
    }

    // Convierte el píxel del dedo en coordenadas de la zona. La base tiene el mismo ancla que el
    // pivote de la zona, así que esas coordenadas sirven tal cual como su anchoredPosition.
    Vector2 LocalPoint(PointerEventData data)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(zone, data.position, data.pressEventCamera, out Vector2 point);
        return point;
    }

    void SetActiveLook(bool active)
    {
        if (group != null) group.alpha = active ? 1f : idleAlpha;
    }
}
