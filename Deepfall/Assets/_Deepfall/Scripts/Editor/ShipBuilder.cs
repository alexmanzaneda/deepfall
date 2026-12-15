using UnityEditor;
using UnityEngine;

// Crea la nave: el prefab ShipModel (solo la parte visual) y lo que cuelga de PlayerShip
// en la escena: faro y burbujas del motor. Lo llama GameBaseBuilder.
public static class ShipBuilder
{
    const string PrefabName = "ShipModel";
    const string LitShader = "Universal Render Pipeline/Lit";

    // El morro mira a +Z. Mide unos 3,5 de punta a punta de las aletas, algo más que su collider
    // (3 de ancho): rozar algo con la punta no hace daño, y eso se agradece al jugar.
    public static void Build(GameObject ship)
    {
        var model = ship.transform.Find("Model");
        for (int i = model.childCount - 1; i >= 0; i--) Object.DestroyImmediate(model.GetChild(i).gameObject);
        PrefabUtility.InstantiatePrefab(ModelPrefab(), model);

        // Estos dos no van dentro de Model: se apaga y se enciende al parpadear, y las
        // burbujas ya emitidas desaparecerían con él.
        Replace(ship, "Headlight", go =>
        {
            go.transform.localPosition = new Vector3(0f, 0f, 1.6f);
            go.transform.localRotation = Quaternion.Euler(10f, 0f, 0f); // un poco hacia abajo: alumbra también el fondo
            var light = go.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = new Color(0.8f, 0.97f, 1f);
            light.intensity = 0f; // la pone BiomeController: cuanto más abajo, más fuerte
            light.range = 75f;
            light.spotAngle = 65f;
            light.innerSpotAngle = 20f;
            light.shadows = LightShadows.None;
        });

        var old = ship.transform.Find("EngineTrail");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var trail = CombatAudioBuilder.Bubbles(ship.transform, "EngineTrail", new Vector3(0f, 0f, -2.1f), 60f, 0.15f, 0.8f);
        var main = trail.main;
        main.playOnAwake = true;
        var shape = trail.shape;
        shape.radius = 0.5f; // salen de todo el aro de la hélice, no de un punto
    }

    static void Replace(GameObject parent, string name, System.Action<GameObject> setup)
    {
        var old = parent.transform.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        setup(go);
    }

    public static GameObject ModelPrefab()
    {
        if (GameBaseBuilder.TryLoad(PrefabName, out var existing)) return existing;

        var hull = GameBaseBuilder.GetMaterial("Ship_Hull", new Color(1f, 0.56f, 0.10f), LitShader);
        var trim = GameBaseBuilder.GetMaterial("Ship_Trim", new Color(0.93f, 0.90f, 0.80f), LitShader);
        var dark = GameBaseBuilder.GetMaterial("Ship_Dark", new Color(0.13f, 0.18f, 0.24f), LitShader);
        var cockpit = GameBaseBuilder.GetMaterial("Ship_Cockpit", new Color(0.30f, 0.95f, 0.90f), LitShader);
        var glow = GameBaseBuilder.Unlit("Ship_Glow", new Color(0.35f, 1f, 0.95f));

        var go = new GameObject(PrefabName);
        var forward = new Vector3(90f, 0f, 0f); // estas mallas van en vertical: se tumban hacia +Z

        // --- Casco ---
        Part(go, LowPolyMeshes.ShipHull(), "Hull", Vector3.zero, forward, new Vector3(1f, 1f, 0.85f), hull);
        Part(go, LowPolyMeshes.ShipNose(), "Nose", Vector3.zero, forward, new Vector3(1f, 1f, 0.85f), trim);
        Part(go, LowPolyMeshes.Cylinder(), "Belt", new Vector3(0f, 0f, -0.62f), forward, new Vector3(1.34f, 0.2f, 1.14f), dark);
        Part(go, LowPolyMeshes.Sphere(), "CockpitFrame", new Vector3(0f, 0.36f, 0.36f), Vector3.zero, new Vector3(0.74f, 0.5f, 1.3f), dark);
        Part(go, LowPolyMeshes.Sphere(), "Cockpit", new Vector3(0f, 0.43f, 0.42f), Vector3.zero, new Vector3(0.62f, 0.52f, 1.1f), cockpit);

        // --- Aletas, con un motor pequeño en cada punta ---
        foreach (int side in new[] { -1, 1 })
        {
            string name = side < 0 ? "Left" : "Right";
            // Girar 180° en Z lleva la aleta derecha al lado izquierdo; 8° más, caen un poco hacia abajo
            float roll = side < 0 ? 188f : -8f;
            Part(go, LowPolyMeshes.Fin(), "Fin" + name, new Vector3(side * 0.4f, -0.02f, -0.15f), new Vector3(0f, 0f, roll), new Vector3(1.2f, 0.2f, 1.3f), hull);
            Part(go, LowPolyMeshes.Fin(), "FinEdge" + name, new Vector3(side * 0.4f, -0.02f, -0.42f), new Vector3(0f, 0f, roll), new Vector3(1.22f, 0.14f, 1.3f), trim);

            float x = side * 1.6f, y = -0.18f;
            Part(go, LowPolyMeshes.Cylinder(), "Pod" + name, new Vector3(x, y, -1.05f), forward, new Vector3(0.34f, 1.05f, 0.34f), dark);
            Part(go, LowPolyMeshes.Cone(), "PodNose" + name, new Vector3(x, y, 0f), forward, new Vector3(0.34f, 0.4f, 0.34f), trim);
            Part(go, LowPolyMeshes.Cylinder(), "PodGlow" + name, new Vector3(x, y, -1.12f), forward, new Vector3(0.24f, 0.1f, 0.24f), glow);
        }

        // --- Timones ---
        Part(go, LowPolyMeshes.Fin(), "TailTop", new Vector3(0f, 0.3f, -0.95f), new Vector3(0f, 0f, 90f), new Vector3(0.75f, 0.16f, 0.85f), hull);
        Part(go, LowPolyMeshes.Fin(), "TailBottom", new Vector3(0f, -0.3f, -0.95f), new Vector3(0f, 0f, -90f), new Vector3(0.45f, 0.16f, 0.7f), hull);

        // --- Hélice dentro de un aro ---
        Part(go, LowPolyMeshes.Ring(), "Duct", new Vector3(0f, 0f, -1.72f), Vector3.zero, new Vector3(1.2f, 1.2f, 1.8f), trim);
        var propeller = new GameObject("Propeller");
        propeller.transform.SetParent(go.transform, false);
        propeller.transform.localPosition = new Vector3(0f, 0f, -1.72f);
        propeller.AddComponent<Propeller>();
        for (int i = 0; i < 4; i++)
        {
            // Cada pala se reparte alrededor del eje (Z) y se tuerce sobre sí misma (X), como una de verdad
            var turn = Quaternion.Euler(0f, 0f, i * 90f) * Quaternion.Euler(50f, 0f, 0f);
            Part(propeller, LowPolyMeshes.Fin(), "Blade_" + i, Vector3.zero, turn.eulerAngles, new Vector3(0.46f, 0.1f, 0.38f), dark);
        }
        Part(go, LowPolyMeshes.Sphere(), "EngineGlow", new Vector3(0f, 0f, -1.82f), Vector3.zero, Vector3.one * 0.3f, glow);

        return GameBaseBuilder.Save(go);
    }

    internal static Renderer Part(GameObject parent, Mesh mesh, string name, Vector3 position, Vector3 euler, Vector3 scale, Material material)
    {
        var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = position;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = scale;
        go.GetComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }
}
