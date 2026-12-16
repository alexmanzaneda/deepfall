using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Piezas de interfaz que comparten el menú, los créditos y el HUD: textos, botones, barras y paneles.
// Al estar en un solo sitio, todas las pantallas tienen el mismo estilo.
public static class UiBuilder
{
    static readonly Color PanelColor = new Color(0.01f, 0.07f, 0.11f, 0.85f);
    static readonly Color Edge = new Color(0.45f, 1f, 0.95f, 0.75f);
    static readonly Color DeepBlue = new Color(0.10f, 0.50f, 0.85f);

    internal static Canvas CreateCanvas(string name)
    {
        var go = new GameObject(name);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; // se adapta a la resolución
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    internal static void CreateEventSystem()
    {
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<InputSystemUIInputModule>(); // al arrancar usa sus acciones por defecto
    }

    // El ancla también es el pivote: las posiciones se miden desde esa esquina de la pantalla.
    internal static RectTransform CreateRect(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = pos;
        rect.sizeDelta = size;
        return rect;
    }

    internal static Image CreateImage(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var image = CreateRect(parent, name, anchor, pos, size).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    internal static BevelPanel CreatePanel(Transform parent, string name, Color color, float bevel, float border,
        Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var panel = CreateRect(parent, name, anchor, pos, size).gameObject.AddComponent<BevelPanel>();
        panel.color = color;
        panel.bevel = bevel;
        panel.border = border;
        panel.borderColor = Edge;
        panel.raycastTarget = false;
        return panel;
    }

    internal static Text CreateText(Transform parent, string name, string content, int size, TextAnchor align,
        Vector2 anchor, Vector2 pos, Vector2 area, Color? color = null)
    {
        var text = CreatePlainText(parent, name, content, size, align, anchor, pos, area, color);
        AddShadow(text, new Vector2(1f, -1f) * Mathf.Max(2f, size * 0.045f));
        return text;
    }

    // Título grande: letras que flotan, con un degradado que se oscurece hacia abajo, como el agua.
    internal static Text CreateTitle(Transform parent, string name, string content, int size, TextAnchor align,
        Vector2 anchor, Vector2 pos, Vector2 area, Color top, Color? bottom = null, float fall = 0f)
    {
        var text = CreatePlainText(parent, name, content, size, align, anchor, pos, area, top);
        var wave = text.gameObject.AddComponent<WavyText>();
        wave.height = size * 0.045f;
        wave.bottomColor = bottom ?? DeepBlue;
        wave.fall = fall;
        // Va después a propósito: copia las letras ya movidas, y así la sombra las sigue
        AddShadow(text, new Vector2(size * 0.03f, -size * 0.04f));
        return text;
    }

    static Text CreatePlainText(Transform parent, string name, string content, int size, TextAnchor align,
        Vector2 anchor, Vector2 pos, Vector2 area, Color? color)
    {
        var text = CreateRect(parent, name, anchor, pos, area).gameObject.AddComponent<Text>();
        text.font = DeepfallFont.Load();
        text.text = content;
        text.fontSize = size;
        text.alignment = align;
        text.color = color ?? Color.white;
        text.raycastTarget = false;
        // Si un texto no cabe, mejor que se salga un poco a que desaparezca
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    // El fondo cambia de claro a oscuro y las letras se han de leer siempre.
    static void AddShadow(Text text, Vector2 distance)
    {
        var shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0.04f, 0.08f, 0.8f);
        shadow.effectDistance = distance;
    }

    internal static RectTransform CreateBar(Transform parent, string name, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        var back = CreatePanel(parent, name, PanelColor, 12f, 2f, anchor, pos, size);
        // Carril interior, con margen: la barra se encoge dentro de él
        var track = CreateRect(back.transform, "Track", Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(track, 5f);
        var fill = CreatePanel(track, "Fill", color, 8f, 0f, Vector2.zero, Vector2.zero, Vector2.zero).rectTransform;
        Stretch(fill);
        return fill;
    }

    internal static Transform CreateOverlay(Transform parent, string name, string title, Color top, Color bottom)
    {
        var panel = CreateImage(parent, name, PanelColor, Vector2.zero, Vector2.zero, Vector2.zero);
        Stretch(panel.rectTransform);
        CreateTitle(panel.transform, "Title", title, 130, TextAnchor.MiddleCenter,
            new Vector2(0.5f, 0.5f), new Vector2(0, 170), new Vector2(1600, 160), top, bottom);
        return panel.transform;
    }

    internal static Button CreateButton(Transform parent, string name, string label, Vector2 pos, Vector2? anchor = null)
    {
        var size = new Vector2(480, 84);
        var panel = CreatePanel(parent, name, Color.white, 20f, 3f, anchor ?? new Vector2(0.5f, 0.5f), pos, size);
        panel.raycastTarget = true;
        var text = CreateText(panel.transform, "Label", label, 40, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), Vector2.zero, size);

        // El cambio de color y de tamaño lo hace ButtonHover, no el propio botón
        var button = panel.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        var hover = panel.gameObject.AddComponent<ButtonHover>();
        hover.panel = panel;
        hover.label = text;
        panel.color = hover.panelColor;
        return button;
    }

    internal static void Stretch(RectTransform rect, float margin = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * margin;
        rect.offsetMax = Vector2.one * -margin;
    }
}
