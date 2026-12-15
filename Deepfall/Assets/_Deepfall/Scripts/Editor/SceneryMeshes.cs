using System.Collections.Generic;
using UnityEngine;

// Genera por código las mallas low-poly del decorado. Solo se usa en el editor.
// Para que las caras se vean planas, cada triángulo tiene sus propios vértices:
// si los compartieran, Unity suavizaría la luz entre caras vecinas.
public static class SceneryMeshes
{
    // Cuerpo de revolución con los vértices algo desplazados: anillos de radio radii[i]
    // a la altura heights[i]. Sirve para rocas, columnas, cristales, corales y chimeneas.
    public static Mesh Lathe(string name, float[] heights, float[] radii, int sides, float jitter, System.Random rng)
    {
        var grid = new Vector3[heights.Length, sides + 1];
        for (int i = 0; i < heights.Length; i++)
        {
            for (int j = 0; j < sides; j++)
            {
                float angle = j * Mathf.PI * 2f / sides;
                float r = radii[i] * (1f + Noise(rng) * jitter);
                grid[i, j] = new Vector3(Mathf.Cos(angle) * r, heights[i] + Noise(rng) * jitter * radii[i] * 0.5f, Mathf.Sin(angle) * r);
            }
            grid[i, sides] = grid[i, 0]; // el último punto es el primero: cierra el anillo
        }
        return Skin(name, grid);
    }

    // Medio aro apoyado en el suelo: arcos de roca y costillas gigantes.
    public static Mesh Arch(string name, float radius, float thickness, int segments, int sides, float jitter, System.Random rng)
    {
        var grid = new Vector3[segments + 1, sides + 1];
        for (int i = 0; i <= segments; i++)
        {
            float t = i * Mathf.PI / segments;
            var outward = new Vector3(Mathf.Cos(t), Mathf.Sin(t), 0f);
            for (int j = 0; j < sides; j++)
            {
                float angle = j * Mathf.PI * 2f / sides;
                float r = thickness * (1f + Noise(rng) * jitter);
                grid[i, j] = outward * radius + (outward * Mathf.Cos(angle) + Vector3.forward * Mathf.Sin(angle)) * r;
            }
            grid[i, sides] = grid[i, 0];
        }
        return Skin(name, grid);
    }

    // Trozo de fondo marino: un valle llano en el centro que sube hacia los lados.
    // El relieve se repite cada 'length', así que se puede poner uno detrás de otro sin cortes.
    public static Mesh Seabed(string name, float width, float length, float step)
    {
        int nx = Mathf.RoundToInt(width / step), nz = Mathf.RoundToInt(length / step);
        var grid = new Vector3[nx + 1, nz + 1];
        for (int i = 0; i <= nx; i++)
            for (int j = 0; j <= nz; j++)
            {
                // X va de derecha a izquierda para que las caras miren hacia arriba:
                // Unity solo dibuja un triángulo por el lado desde el que sus vértices giran en sentido horario.
                float x = width * 0.5f - i * step, z = j * step;
                float side = Mathf.Max(0f, Mathf.Abs(x) - 14f);
                // Mezclar el ruido con el mismo ruido desplazado hace que principio y final coincidan
                float noise = Mathf.Lerp(Bumps(x, z + length), Bumps(x, z), z / length);
                grid[i, j] = new Vector3(x, side * 0.28f + noise * (1.2f + side * 0.16f), z);
            }
        return Skin(name, grid);
    }

    static float Bumps(float x, float z) => Mathf.PerlinNoise(x * 0.06f + 50f, z * 0.06f + 50f) - 0.5f;

    // Une una cuadrícula de puntos con dos triángulos por celda.
    static Mesh Skin(string name, Vector3[,] grid)
    {
        var vertices = new List<Vector3>();
        for (int i = 0; i < grid.GetLength(0) - 1; i++)
            for (int j = 0; j < grid.GetLength(1) - 1; j++)
            {
                Vector3 a = grid[i, j], b = grid[i, j + 1], c = grid[i + 1, j], d = grid[i + 1, j + 1];
                vertices.AddRange(new[] { a, c, b, b, c, d });
            }

        var triangles = new int[vertices.Count];
        for (int i = 0; i < triangles.Length; i++) triangles[i] = i;

        var mesh = new Mesh { name = name };
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static float Noise(System.Random rng) => (float)rng.NextDouble() * 2f - 1f;
}
