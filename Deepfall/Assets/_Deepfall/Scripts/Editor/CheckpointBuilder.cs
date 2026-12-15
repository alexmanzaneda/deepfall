using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Crea el arco de checkpoint y pone uno en cada punto de control. Lo llama GameBaseBuilder.
public static class CheckpointBuilder
{
    const string PrefabName = "CheckpointGate";
    const float FloorY = -8f;

    // La nave llega a 8 de lado y 4,5 de alto: el arco, apoyado en el fondo, queda por fuera.
    const float Radius = 17f;
    const int Lamps = 9;

    public static void Place(Transform parent, float[] startPoints)
    {
        var prefab = Prefab();
        for (int i = 1; i <= 2; i++) // el 0 es el inicio y el 3 el boss
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.position = new Vector3(0f, FloorY - 0.5f, startPoints[i]);
            var gate = go.GetComponent<CheckpointGate>();
            gate.index = i;
            PrefabUtility.RecordPrefabInstancePropertyModifications(gate);
        }
    }

    static GameObject Prefab()
    {
        if (GameBaseBuilder.TryLoad(PrefabName, out var existing)) return existing;

        var stone = GameBaseBuilder.GetMaterial("Gate_Stone", new Color(0.20f, 0.26f, 0.34f), "Universal Render Pipeline/Lit");
        var trim = GameBaseBuilder.GetMaterial("Gate_Trim", new Color(0.93f, 0.90f, 0.80f), "Universal Render Pipeline/Lit");
        var light = GameBaseBuilder.Unlit("Gate_Light", new Color(0.2f, 1.2f, 2f));

        var go = new GameObject(PrefabName);
        ShipBuilder.Part(go, LowPolyMeshes.GateFrame(), "Frame", Vector3.zero, Vector3.zero, new Vector3(Radius, Radius, Radius), stone);
        var tube = ShipBuilder.Part(go, LowPolyMeshes.GateTube(), "Tube", Vector3.zero, Vector3.zero, new Vector3(Radius, Radius, Radius), light);

        var lamps = new List<Renderer>();
        for (int i = 0; i < Lamps; i++)
        {
            // De 12° a 168°: los faros de los extremos no quedan enterrados
            float angle = Mathf.Lerp(12f, 168f, i / (Lamps - 1f));
            var turn = Quaternion.Euler(0f, 0f, angle);
            Vector3 position = turn * Vector3.right * Radius;
            ShipBuilder.Part(go, LowPolyMeshes.Cylinder(), "Mount_" + i, position - turn * Vector3.right * 0.9f, new Vector3(0f, 0f, angle - 90f), new Vector3(1.7f, 1.9f, 2.1f), trim);
            lamps.Add(ShipBuilder.Part(go, LowPolyMeshes.Sphere(), "Lamp_" + i, position - turn * Vector3.right * 1.5f, new Vector3(0f, 0f, angle), new Vector3(1.7f, 1.9f, 1.9f), light));
        }

        var glow = new GameObject("Glow").AddComponent<Light>();
        glow.transform.SetParent(go.transform, false);
        glow.transform.localPosition = new Vector3(0f, Radius * 0.75f, 0f);
        glow.type = LightType.Point;
        glow.range = 30f;
        glow.color = new Color(0.1f, 0.7f, 1f);
        glow.intensity = 60f;

        var gate = go.AddComponent<CheckpointGate>();
        gate.lamps = lamps.ToArray();
        gate.tube = tube;
        gate.glow = glow;
        gate.burstEffect = GameBaseBuilder.ParticlePrefab("FX_Checkpoint", new Color(0.45f, 1f, 0.65f), 16, 9f, 0.4f, 0.9f);
        return GameBaseBuilder.Save(go);
    }
}
