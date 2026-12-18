using UnityEngine;
using UnityEngine.UI;

// Número en dígitos de siete segmentos, como un display de instrumento. Igual que BevelPanel, es un
// Graphic que calcula sus propios vértices: no hay imágenes ni tipografía.
//
// Cada dígito tiene 7 segmentos con nombre de letra:     a
//                                                      f   b
//                                                        g
//                                                      e   c
//                                                        d
// Los segmentos apagados también se dibujan, muy tenues: es lo que hace que parezca un display real.
[RequireComponent(typeof(CanvasRenderer))]
public class SegmentDisplay : MaskableGraphic
{
    [Tooltip("Cuántos dígitos tiene. Un valor que no cabe se queda en el máximo (99, 999...)")]
    public int digits = 2;

    [Tooltip("Si está marcado, los ceros de la izquierda se ven (007); si no, quedan apagados (  7)")]
    public bool leadingZeros = true;

    [Tooltip("Inclinación de los dígitos, como en los displays de verdad. 0 = rectos")]
    public float slant = 0.08f;

    [Tooltip("Color de la placa que hay detrás. Los segmentos apagados mezclan este color con el suyo")]
    public Color backColor = new Color(0.02f, 0.08f, 0.11f);
    [Tooltip("Cuánto se ven los segmentos apagados: 0 = nada, 1 = como los encendidos")]
    [Range(0f, 1f)] public float offMix = 0.1f;

    [SerializeField] int current;

    // Un bit por segmento, en el orden a, b, c, d, e, f, g (bit 0 = a). Índice = la cifra.
    static readonly byte[] Masks = { 0x3F, 0x06, 0x5B, 0x4F, 0x66, 0x6D, 0x7D, 0x07, 0x7F, 0x6F };

    public int Value
    {
        get => current;
        set
        {
            if (current == value) return;
            current = value;
            SetVerticesDirty(); // pide a Unity que vuelva a llamar a OnPopulateMesh
        }
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0f || rect.height <= 0f || digits <= 0) return;

        // La inclinación desplaza la parte de arriba a la derecha: le dejamos sitio.
        float lean = rect.height * slant;
        float gap = rect.width * 0.08f;
        float cellWidth = (rect.width - lean - gap * (digits - 1)) / digits;
        float thickness = Mathf.Min(cellWidth * 0.24f, rect.height * 0.14f);

        // Los apagados son opacos: con transparencia, la mezcla de colores lineal de URP los aclara
        // demasiado. Al salir del color actual, siguen al display cuando cambia de color.
        Color off = Color.Lerp(backColor, color, offMix);
        off.a = color.a;

        int max = (int)Mathf.Pow(10, digits) - 1;
        int number = Mathf.Clamp(current, 0, max);

        // De derecha a izquierda: el último dígito son las unidades
        for (int i = digits - 1; i >= 0; i--)
        {
            var cell = new Rect(rect.x + i * (cellWidth + gap), rect.y, cellWidth, rect.height);
            // Un cero a la izquierda se apaga, salvo el de las unidades (el valor 0 se ve como "0")
            bool blank = !leadingZeros && number == 0 && i < digits - 1;
            DrawDigit(mesh, cell, thickness, blank ? (byte)0 : Masks[number % 10], off);
            number /= 10;
        }
    }

    void DrawDigit(VertexHelper mesh, Rect cell, float t, byte mask, Color off)
    {
        float h = t * 0.5f;
        float left = cell.xMin + h, right = cell.xMax - h;
        float top = cell.yMax - h, middle = cell.center.y, bottom = cell.yMin + h;

        Vector2[,] segments =
        {
            { new Vector2(left, top), new Vector2(right, top) },         // a
            { new Vector2(right, middle), new Vector2(right, top) },     // b
            { new Vector2(right, bottom), new Vector2(right, middle) },  // c
            { new Vector2(left, bottom), new Vector2(right, bottom) },   // d
            { new Vector2(left, bottom), new Vector2(left, middle) },    // e
            { new Vector2(left, middle), new Vector2(left, top) },       // f
            { new Vector2(left, middle), new Vector2(right, middle) },   // g
        };

        for (int s = 0; s < 7; s++)
        {
            bool on = (mask & (1 << s)) != 0;
            DrawSegment(mesh, segments[s, 0], segments[s, 1], h, cell.yMin, on ? color : off);
        }
    }

    // Hexágono alargado de 'from' a 'to', con las puntas en pico. Se acorta un poco por cada lado
    // para dejar una ranura entre segmentos vecinos, como en los displays de verdad.
    void DrawSegment(VertexHelper mesh, Vector2 from, Vector2 to, float h, float baseline, Color segmentColor)
    {
        Vector2 dir = (to - from).normalized;
        Vector2 side = new Vector2(-dir.y, dir.x); // perpendicular
        from += dir * h * 0.3f;
        to -= dir * h * 0.3f;

        Vector2[] points =
        {
            from, from + dir * h + side * h, to - dir * h + side * h,
            to, to - dir * h - side * h, from + dir * h - side * h,
        };

        // Inclinación: cuanto más arriba está un punto, más se desplaza a la derecha
        for (int i = 0; i < points.Length; i++)
            points[i].x += (points[i].y - baseline) * slant;

        UiMesh.Polygon(mesh, points, segmentColor);
    }
}
