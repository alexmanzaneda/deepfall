using UnityEngine;
using UnityEngine.UI;

// Rectángulo con las esquinas cortadas, para botones, paneles y barras. Va a juego con la
// tipografía y con el low-poly. Un Graphic es cualquier cosa que se dibuja en la interfaz:
// aquí no se usa una imagen, se calculan los vértices, y por eso se ve nítido a cualquier tamaño.
[RequireComponent(typeof(CanvasRenderer))]
public class BevelPanel : MaskableGraphic
{
    [Tooltip("Tamaño del corte de las esquinas, en píxeles de la interfaz")]
    public float bevel = 18f;
    [Tooltip("Grosor del borde. 0 = sin borde")]
    public float border;
    public Color borderColor = Color.white;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect rect = GetPixelAdjustedRect();
        if (rect.width <= 0f || rect.height <= 0f) return;

        var inside = new Rect(rect.x + border, rect.y + border, rect.width - 2f * border, rect.height - 2f * border);
        Vector2[] outer = Corners(rect, bevel), inner = Corners(inside, bevel - border * 0.6f);

        // Relleno: un abanico de triángulos desde el centro
        mesh.AddVert(rect.center, color, Vector2.zero);
        foreach (Vector2 corner in inner) mesh.AddVert(corner, color, Vector2.zero);
        for (int i = 0; i < 8; i++) mesh.AddTriangle(0, 1 + i, 1 + (i + 1) % 8);
        if (border <= 0f) return;

        // Borde: una tira entre el contorno de fuera y el de dentro
        int first = mesh.currentVertCount;
        for (int i = 0; i < 8; i++)
        {
            mesh.AddVert(outer[i], borderColor, Vector2.zero);
            mesh.AddVert(inner[i], borderColor, Vector2.zero);
        }
        for (int i = 0; i < 8; i++)
        {
            int a = first + i * 2, b = first + (i + 1) % 8 * 2;
            mesh.AddTriangle(a, b, b + 1);
            mesh.AddTriangle(a, b + 1, a + 1);
        }
    }

    static Vector2[] Corners(Rect r, float cut)
    {
        cut = Mathf.Clamp(cut, 0f, Mathf.Min(r.width, r.height) * 0.5f);
        return new[]
        {
            new Vector2(r.xMin + cut, r.yMax), new Vector2(r.xMax - cut, r.yMax),
            new Vector2(r.xMax, r.yMax - cut), new Vector2(r.xMax, r.yMin + cut),
            new Vector2(r.xMax - cut, r.yMin), new Vector2(r.xMin + cut, r.yMin),
            new Vector2(r.xMin, r.yMin + cut), new Vector2(r.xMin, r.yMax - cut),
        };
    }
}
