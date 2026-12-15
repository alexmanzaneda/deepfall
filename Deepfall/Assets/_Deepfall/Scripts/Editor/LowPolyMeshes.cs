using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Mallas low-poly propias, calculadas por código y guardadas como assets en Meshes/.
// Lo que les da el aspecto facetado es no compartir vértices entre triángulos: así cada cara
// tiene su propia normal y se ilumina con un color plano, sin suavizar las aristas.
public static class LowPolyMeshes
{
    const string Folder = "Assets/_Deepfall/Meshes";

    // Esfera de diámetro 1
    public static Mesh Sphere() => GetOrCreate("LP_Sphere", BuildSphere);

    // Cono con la base (diámetro 1) en el origen y la punta en Y = 1
    public static Mesh Cone() => GetOrCreate("LP_Cone", () => BuildPrism(7, 0.5f, 0f));

    // Cilindro de 7 lados, diámetro 1, de Y = 0 a Y = 1
    public static Mesh Cylinder() => GetOrCreate("LP_Cylinder", () => BuildPrism(7, 0.5f, 0.5f));

    // Como el cilindro, pero algo más estrecho por arriba: eslabones del tentáculo
    public static Mesh Segment() => GetOrCreate("LP_Segment", () => BuildPrism(7, 0.5f, 0.43f));

    // Cono cortado: rocas de la base de los obstáculos
    public static Mesh Mound() => GetOrCreate("LP_Mound", () => BuildPrism(8, 0.5f, 0.27f));

    // Anillo de diámetro exterior 1, tumbado alrededor del eje Z (se ve de frente)
    public static Mesh Ring() => GetOrCreate("LP_Ring", () => BuildRing(12, 5, 0.4f, 0.1f));

    // Aleta: la raíz, de largo 1 en Z, en el origen; la punta, más corta y echada atrás, en X = 1
    public static Mesh Fin() => GetOrCreate("LP_Fin", BuildFin);

    // Casco de la nave y la tapa del morro. Van en vertical, con el morro hacia arriba (+Y)
    public static Mesh ShipHull() => GetOrCreate("LP_ShipHull", () => SceneryMeshes.Lathe("LP_ShipHull",
        new[] { -1.6f, -1.55f, -1f, -0.2f, 0.6f, 1.1f, 1.4f }, new[] { 0f, 0.26f, 0.52f, 0.66f, 0.6f, 0.4f, 0f }, 8, 0f, new System.Random(1)));
    public static Mesh ShipNose() => GetOrCreate("LP_ShipNose", () => SceneryMeshes.Lathe("LP_ShipNose",
        new[] { 0.85f, 0.86f, 1.12f, 1.45f }, new[] { 0f, 0.53f, 0.42f, 0f }, 8, 0f, new System.Random(1)));

    // Arco de checkpoint, de radio 1: la estructura de piedra y el tubo de luz que va por dentro
    public static Mesh GateFrame() => GetOrCreate("LP_GateFrame", () =>
        SceneryMeshes.Arch("LP_GateFrame", 1f, 0.07f, 14, 5, 0.12f, new System.Random(7)));
    public static Mesh GateTube() => GetOrCreate("LP_GateTube", () =>
        SceneryMeshes.Arch("LP_GateTube", 0.925f, 0.012f, 28, 5, 0f, new System.Random(7)));

    static Mesh GetOrCreate(string name, System.Func<Mesh> build)
    {
        string path = Folder + "/" + name + ".asset";
        var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (mesh != null) return mesh;

        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Deepfall", "Meshes");
        mesh = build();
        mesh.name = name;
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    // Empezamos con un octaedro (8 caras) y partimos cada cara en 4 dos veces (8 → 32 → 128),
    // empujando los vértices nuevos hasta la superficie de la esfera.
    static Mesh BuildSphere()
    {
        var triangles = new List<Vector3>();
        Vector3[] equator = { Vector3.right, Vector3.forward, Vector3.left, Vector3.back };
        for (int i = 0; i < 4; i++)
        {
            Vector3 a = equator[i], b = equator[(i + 1) % 4];
            triangles.AddRange(new[] { a, b, Vector3.up });
            triangles.AddRange(new[] { a, b, Vector3.down });
        }

        for (int pass = 0; pass < 2; pass++)
        {
            var split = new List<Vector3>();
            for (int i = 0; i < triangles.Count; i += 3)
            {
                Vector3 a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector3 ab = (a + b).normalized, bc = (b + c).normalized, ca = (c + a).normalized;
                split.AddRange(new[] { a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca });
            }
            triangles = split;
        }

        var builder = new Builder();
        for (int i = 0; i < triangles.Count; i += 3)
            builder.Triangle(triangles[i] * 0.5f, triangles[i + 1] * 0.5f, triangles[i + 2] * 0.5f, Vector3.zero);
        return builder.ToMesh();
    }

    // Prisma de altura 1 con radios distintos abajo y arriba. Con radio 0 arriba es un cono.
    static Mesh BuildPrism(int sides, float bottom, float top)
    {
        var builder = new Builder();
        Vector3 inside = Vector3.up * 0.4f; // un punto interior cualquiera
        for (int i = 0; i < sides; i++)
        {
            Vector3 d0 = Direction(i, sides), d1 = Direction(i + 1, sides);
            Vector3 a = d0 * bottom, b = d1 * bottom;
            Vector3 c = d0 * top + Vector3.up, d = d1 * top + Vector3.up;

            builder.Triangle(a, b, Vector3.zero, inside); // tapa de abajo
            builder.Triangle(a, b, d, inside);            // lado
            if (top <= 0f) continue;
            builder.Triangle(a, d, c, inside);
            builder.Triangle(c, d, Vector3.up, inside);   // tapa de arriba
        }
        return builder.ToMesh();
    }

    static Mesh BuildFin()
    {
        // Contorno visto desde arriba, en orden: raíz delante, punta delante, punta detrás, raíz detrás
        Vector3[] outline = { new Vector3(0f, 0f, 0.5f), new Vector3(1f, 0f, -0.1f), new Vector3(1f, 0f, -0.5f), new Vector3(0f, 0f, -0.5f) };
        float[] thickness = { 0.5f, 0.25f, 0.25f, 0.5f }; // más fina en la punta
        Vector3 inside = new Vector3(0.4f, 0f, -0.1f);

        Vector3 Top(int i) => outline[i % 4] + Vector3.up * thickness[i % 4];
        Vector3 Bottom(int i) => outline[i % 4] + Vector3.down * thickness[i % 4];

        var builder = new Builder();
        builder.Triangle(Top(0), Top(1), Top(2), inside);
        builder.Triangle(Top(0), Top(2), Top(3), inside);
        builder.Triangle(Bottom(0), Bottom(1), Bottom(2), inside);
        builder.Triangle(Bottom(0), Bottom(2), Bottom(3), inside);
        for (int i = 0; i < 4; i++)
        {
            builder.Triangle(Top(i), Top(i + 1), Bottom(i + 1), inside);
            builder.Triangle(Top(i), Bottom(i + 1), Bottom(i), inside);
        }
        return builder.ToMesh();
    }

    static Vector3 Direction(int i, int sides)
    {
        float angle = i * Mathf.PI * 2f / sides;
        return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
    }

    // Un toro: un círculo pequeño (el tubo) que da la vuelta a un círculo grande.
    static Mesh BuildRing(int segments, int tubeSides, float radius, float tube)
    {
        Vector3 Center(int s)
        {
            float angle = s * Mathf.PI * 2f / segments;
            return new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
        }
        Vector3 Point(int s, int t)
        {
            float angle = t * Mathf.PI * 2f / tubeSides;
            Vector3 outwards = Center(s).normalized;
            return Center(s) + (outwards * Mathf.Cos(angle) + Vector3.forward * Mathf.Sin(angle)) * tube;
        }

        var builder = new Builder();
        for (int s = 0; s < segments; s++)
        {
            Vector3 inside = (Center(s) + Center(s + 1)) * 0.5f; // centro del tubo en este tramo
            for (int t = 0; t < tubeSides; t++)
            {
                Vector3 a = Point(s, t), b = Point(s + 1, t), c = Point(s + 1, t + 1), d = Point(s, t + 1);
                builder.Triangle(a, b, c, inside);
                builder.Triangle(a, c, d, inside);
            }
        }
        return builder.ToMesh();
    }

    // Acumula triángulos sueltos. Unity solo dibuja la cara por la que los vértices giran en
    // sentido horario: en vez de cuidar el orden a mano, damos un punto interior y le damos la
    // vuelta al triángulo si mira hacia él.
    class Builder
    {
        readonly List<Vector3> vertices = new List<Vector3>();

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 inside)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            Vector3 outwards = (a + b + c) / 3f - inside;
            if (Vector3.Dot(normal, outwards) < 0f) (b, c) = (c, b);
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
        }

        public Mesh ToMesh()
        {
            var indices = new int[vertices.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
