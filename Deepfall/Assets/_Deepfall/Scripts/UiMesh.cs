using UnityEngine;
using UnityEngine.UI;

// Ayudas para los Graphic que calculan sus propios vértices (SegmentDisplay, ArcGauge).
//
// La interfaz no tiene antialiasing: el borde de un triángulo inclinado sale en escalera.
// El truco es rodear cada forma de una franja muy fina (un píxel) que va de su color a
// transparente. La tarjeta gráfica mezcla esa franja con el fondo y el borde se ve suave.
public static class UiMesh
{
    // Ancho de la franja suave, en píxeles de la interfaz
    public const float Feather = 1.2f;

    // Polígono convexo relleno, con el borde suavizado.
    public static void Polygon(VertexHelper mesh, Vector2[] points, Color color)
    {
        int n = points.Length;
        Vector2 center = Vector2.zero;
        foreach (Vector2 p in points) center += p;
        center /= n;

        var clear = new Color(color.r, color.g, color.b, 0f);
        int first = mesh.currentVertCount;

        // Relleno: abanico desde el centro
        mesh.AddVert(center, color, Vector2.zero);
        foreach (Vector2 p in points) mesh.AddVert(p, color, Vector2.zero);
        for (int i = 0; i < n; i++)
            mesh.AddTriangle(first, first + 1 + i, first + 1 + (i + 1) % n);

        // Franja: cada vértice se repite desplazado hacia fuera, ya transparente
        int outer = mesh.currentVertCount;
        for (int i = 0; i < n; i++)
            mesh.AddVert(points[i] + OutwardOffset(points, i, center), clear, Vector2.zero);
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            int a = first + 1 + i, b = first + 1 + j;
            mesh.AddTriangle(a, b, outer + j);
            mesh.AddTriangle(a, outer + j, outer + i);
        }
    }

    // Hacia dónde y cuánto se mueve un vértice para que la franja tenga el mismo ancho en todos
    // los lados: la media de las normales de sus dos aristas, alargada en las esquinas agudas.
    static Vector2 OutwardOffset(Vector2[] points, int i, Vector2 center)
    {
        int n = points.Length;
        Vector2 prev = points[(i + n - 1) % n], p = points[i], next = points[(i + 1) % n];
        Vector2 n1 = EdgeNormal(prev, p, center), n2 = EdgeNormal(p, next, center);
        Vector2 dir = (n1 + n2).normalized;
        float stretch = Mathf.Max(0.35f, Vector2.Dot(dir, n1));
        return dir * (Feather / stretch);
    }

    // Normal de la arista a-b que apunta hacia fuera del polígono
    static Vector2 EdgeNormal(Vector2 a, Vector2 b, Vector2 center)
    {
        Vector2 edge = (b - a).normalized;
        var normal = new Vector2(edge.y, -edge.x);
        return Vector2.Dot(normal, (a + b) * 0.5f - center) < 0f ? -normal : normal;
    }
}
