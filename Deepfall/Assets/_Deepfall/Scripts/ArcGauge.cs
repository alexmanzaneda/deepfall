using UnityEngine;
using UnityEngine.UI;

// Medidor en forma de arco: una barra doblada que se llena de izquierda a derecha, por arriba.
// Lo usa el escudo. No lleva aguja: se lee igual que una barra, pero parece un instrumento.
// Como BevelPanel, es un Graphic que calcula sus vértices. El arco tiene pocos tramos a propósito,
// para que se vean las facetas, como en los modelos low-poly.
[RequireComponent(typeof(CanvasRenderer))]
public class ArcGauge : MaskableGraphic
{
    [Tooltip("Grados que abarca el arco. Con 240 queda abierto por abajo")]
    public float sweep = 240f;
    [Tooltip("Grosor del arco, en píxeles de la interfaz")]
    public float thickness = 14f;
    [Tooltip("Tramos rectos del arco entero. Pocos = más facetado")]
    public int steps = 20;
    [Tooltip("Color de la placa que hay detrás. La parte vacía mezcla este color con el del arco")]
    public Color backColor = new Color(0.02f, 0.08f, 0.11f);
    [Tooltip("Cuánto color del arco lleva la parte vacía: 0 = invisible, 1 = como la llena")]
    [Range(0f, 1f)] public float trackMix = 0.22f;

    [SerializeField, Range(0f, 1f)] float fill = 1f;

    public float Fill
    {
        get => fill;
        set
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(fill, value)) return;
            fill = value;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0f || rect.height <= 0f || steps <= 0) return;

        float outer = Mathf.Min(rect.width, rect.height) * 0.5f - UiMesh.Feather; // sitio para la franja suave
        float inner = Mathf.Max(0f, outer - thickness);
        // Los ángulos se miden desde la derecha y en sentido antihorario. El arco empieza abajo a la
        // izquierda (90° + la mitad del arco) y avanza en sentido horario, por arriba.
        float start = 90f + sweep * 0.5f;

        // Primero el fondo entero y encima la parte llena, que tapa lo que le toca
        float step = sweep / steps;
        // La parte vacía es opaca: con transparencia, la mezcla de colores lineal de URP la aclara demasiado.
        // Al salir del color actual, cambia sola cuando el escudo pasa a ámbar o a rojo.
        Color track = Color.Lerp(backColor, color, trackMix);
        track.a = color.a;
        DrawArc(mesh, rect.center, inner, outer, start, step, sweep, track);
        if (fill > 0f)
            DrawArc(mesh, rect.center, inner, outer, start, step, sweep * fill, color);
    }

    // Tira de cuadriláteros entre el radio interior y el exterior: empieza en 'from' grados y avanza
    // 'length' grados en sentido horario, en tramos de 'step'. El último tramo puede ser más corto.
    // Así la parte llena tiene las mismas facetas que el fondo y encaja encima.
    // Cada ángulo tiene cuatro vértices: los dos del arco y, uno por fuera y otro por dentro, los de
    // la franja transparente que suaviza el borde (ver UiMesh).
    static void DrawArc(VertexHelper mesh, Vector2 center, float inner, float outer,
                        float from, float step, float length, Color arcColor)
    {
        var clear = new Color(arcColor.r, arcColor.g, arcColor.b, 0f);
        float[] radii = { outer + UiMesh.Feather, outer, inner, Mathf.Max(0f, inner - UiMesh.Feather) };
        Color[] colors = { clear, arcColor, arcColor, clear };

        int first = mesh.currentVertCount;
        int count = Mathf.CeilToInt(length / step - 0.001f);
        for (int i = 0; i <= count; i++)
        {
            float angle = (from - Mathf.Min(i * step, length)) * Mathf.Deg2Rad;
            var dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            for (int r = 0; r < 4; r++)
                mesh.AddVert(center + dir * radii[r], colors[r], Vector2.zero);
        }
        for (int i = 0; i < count; i++)
        {
            for (int r = 0; r < 3; r++)
            {
                int a = first + i * 4 + r, b = a + 4;
                mesh.AddTriangle(a, b, b + 1);
                mesh.AddTriangle(a, b + 1, a + 1);
            }
        }
    }
}
