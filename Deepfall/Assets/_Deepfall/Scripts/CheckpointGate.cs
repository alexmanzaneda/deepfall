using System.Collections;
using UnityEngine;

// Arco que marca un checkpoint. Late en azul mientras espera y, cuando la nave lo cruza,
// sus faros se encienden en verde desde los lados hasta arriba.
// No decide nada: quien guarda el checkpoint es GameManager. El arco solo lo enseña.
public class CheckpointGate : MonoBehaviour
{
    [Tooltip("Qué checkpoint es: 1 o 2 (el mismo número que GameSession.StartPoint)")]
    public int index = 1;

    [Tooltip("Faros, ordenados de un pie del arco al otro")]
    public Renderer[] lamps;
    [Tooltip("Tubo de luz que recorre el arco por dentro")]
    public Renderer tube;
    public Light glow;
    public GameObject burstEffect;

    [ColorUsage(false, true)] public Color waitingColor = new Color(0.2f, 1.2f, 2f);
    [ColorUsage(false, true)] public Color reachedColor = new Color(0.5f, 1.9f, 0.9f);

    public Color reachedLight = new Color(0.4f, 1f, 0.6f);

    [Tooltip("Segundos entre un faro y el siguiente")]
    public float lampDelay = 0.05f;

    const float GlowIntensity = 130f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    MaterialPropertyBlock block;
    bool reached;

    void Start()
    {
        block = new MaterialPropertyBlock();
        // Si reaparecemos aquí, o hemos saltado más adelante, ya está encendido y sin celebración.
        reached = GameSession.StartPoint >= index;
        if (!reached) return;
        PaintAll(reachedColor);
        glow.intensity = GlowIntensity;
        glow.color = reachedLight;
    }

    void Update()
    {
        if (reached) return;

        if (GameSession.StartPoint >= index)
        {
            reached = true;
            StartCoroutine(LightUp());
            return;
        }
        // Mathf.Sin va de -1 a 1; aquí se convierte en un brillo entre 0,4 y 1.
        PaintAll(waitingColor * (0.7f + 0.3f * Mathf.Sin(Time.time * 3f)));
    }

    IEnumerator LightUp()
    {
        Paint(tube, reachedColor);
        glow.color = reachedLight;
        glow.intensity = GlowIntensity;

        // De dos en dos: uno de cada pie, hasta juntarse en el de arriba.
        for (int i = 0; i <= (lamps.Length - 1) / 2; i++)
        {
            TurnOn(lamps[i]);
            int other = lamps.Length - 1 - i;
            if (other != i) TurnOn(lamps[other]);
            yield return new WaitForSeconds(lampDelay);
        }
    }

    void TurnOn(Renderer lamp)
    {
        Paint(lamp, reachedColor);
        Instantiate(burstEffect, lamp.transform.position, Quaternion.identity);
    }

    void PaintAll(Color color)
    {
        Paint(tube, color);
        foreach (var lamp in lamps) Paint(lamp, color);
    }

    // Cambia el color solo de esta pieza, sin tocar el material que comparte con las demás.
    void Paint(Renderer part, Color color)
    {
        block.SetColor(BaseColor, color);
        part.SetPropertyBlock(block);
    }
}
