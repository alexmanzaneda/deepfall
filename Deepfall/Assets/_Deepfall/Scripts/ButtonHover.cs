using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Respuesta visual de un botón: al pasar el ratón se desliza, crece y se ilumina; al pulsarlo se hunde.
public class ButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public BevelPanel panel;
    public Text label;

    public Color panelColor = new Color(0.02f, 0.16f, 0.24f, 0.82f);
    public Color panelHover = new Color(0.06f, 0.46f, 0.56f, 0.95f);
    public Color labelColor = Color.white;
    public Color labelHover = new Color(1f, 0.93f, 0.62f);

    [Tooltip("Píxeles que se desplaza a la derecha")]
    public float slide = 16f;
    [Tooltip("Rapidez del cambio: 8 = tarda 1/8 de segundo")]
    public float speed = 8f;

    RectTransform rect;
    Vector2 home;
    float shown; // de 0 (normal) a 1 (con el ratón encima)
    bool over, pressed;

    void Awake()
    {
        rect = (RectTransform)transform;
        home = rect.anchoredPosition;
    }

    // Si el panel se cierra con el ratón encima, no llega el aviso de salida: se reinicia aquí.
    void OnEnable()
    {
        over = pressed = false;
        shown = 0f;
    }

    void Update()
    {
        shown = Mathf.MoveTowards(shown, over ? 1f : 0f, speed * Time.unscaledDeltaTime); // también en pausa
        float t = Mathf.SmoothStep(0f, 1f, shown);
        rect.anchoredPosition = home + Vector2.right * (slide * t);
        rect.localScale = Vector3.one * ((1f + 0.04f * t) * (pressed ? 0.95f : 1f));
        panel.color = Color.Lerp(panelColor, panelHover, t);
        label.color = Color.Lerp(labelColor, labelHover, t);
    }

    public void OnPointerEnter(PointerEventData e) => over = true;
    public void OnPointerExit(PointerEventData e) => over = pressed = false;
    public void OnPointerDown(PointerEventData e) => pressed = true;
    public void OnPointerUp(PointerEventData e) => pressed = false;
}
