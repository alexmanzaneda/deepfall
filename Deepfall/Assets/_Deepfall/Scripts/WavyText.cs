using UnityEngine;
using UnityEngine.UI;

// Mueve cada letra de un Text arriba y abajo, como si flotara, y le da un degradado vertical.
// Un texto es una malla con cuatro vértices por letra: un BaseMeshEffect puede retocarla
// justo antes de dibujarla, sin cambiar el texto.
[RequireComponent(typeof(Text))]
public class WavyText : BaseMeshEffect
{
    [Tooltip("Píxeles que sube y baja cada letra")]
    public float height = 10f;
    public float speed = 1.6f;
    [Tooltip("Desfase entre una letra y la siguiente: más alto = olas más cortas")]
    public float letterOffset = 0.55f;
    [Tooltip("Color de la parte de abajo. Arriba manda el color del Text")]
    public Color bottomColor = Color.white;

    [Header("Entrada")]
    [Tooltip("Píxeles que baja cada letra al aparecer. 0 = sin entrada")]
    public float fall;
    public float fallTime = 0.9f;
    public float fallDelay = 0.09f;

    float startTime;

    protected override void OnEnable()
    {
        base.OnEnable();
        startTime = Time.unscaledTime;
    }

    // unscaledTime: en la pausa el tiempo del juego está parado, pero el título sigue flotando.
    void Update() => graphic.SetVerticesDirty();

    public override void ModifyMesh(VertexHelper mesh)
    {
        if (!IsActive() || !Application.isPlaying) return;

        float now = Time.unscaledTime;
        var vertex = new UIVertex();
        for (int i = 0; i + 3 < mesh.currentVertCount; i += 4)
        {
            int letter = i / 4;
            float offset = Mathf.Sin(now * speed - letter * letterOffset) * height;
            float alpha = 1f;
            if (fall > 0f)
            {
                // Cada letra empieza a caer un poco después que la anterior y frena al llegar.
                float t = Mathf.Clamp01((now - startTime - letter * fallDelay) / fallTime);
                float left = 1f - t;
                offset += left * left * left * fall;
                alpha = t;
            }
            for (int corner = 0; corner < 4; corner++)
            {
                mesh.PopulateUIVertex(ref vertex, i + corner);
                // Orden de los vértices: arriba izquierda, arriba derecha, abajo derecha, abajo izquierda
                Color top = vertex.color;
                Color tint = corner < 2 ? top : bottomColor;
                tint.a = top.a * alpha;
                vertex.color = tint;
                vertex.position += Vector3.up * offset;
                mesh.SetUIVertex(vertex, i + corner);
            }
        }
    }
}
