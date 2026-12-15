using UnityEngine;

// Esfera semitransparente que crece y se desvanece: la onda expansiva de la bomba.
public class Shockwave : MonoBehaviour
{
    [Tooltip("Radio final. Es relativo al padre: 1 = el radio de la explosión")]
    public float radius = 1f;

    public float duration = 0.5f;

    [Tooltip("Opcional: luz que se apaga a la vez que la onda")]
    public Light flash;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    Renderer rend;
    MaterialPropertyBlock block;
    Color color;
    float flashIntensity;
    float elapsed;

    void Awake()
    {
        rend = GetComponent<Renderer>();
        color = rend.sharedMaterial.GetColor(BaseColor);
        block = new MaterialPropertyBlock(); // cambia el color solo de esta esfera, no del material
        if (flash != null) flashIntensity = flash.intensity;
        Apply(0f);
    }

    void Update()
    {
        elapsed += Time.deltaTime;
        float t = elapsed / duration; // de 0 a 1
        if (t >= 1f)
        {
            if (flash != null) flash.enabled = false;
            gameObject.SetActive(false);
            return;
        }
        Apply(t);
    }

    void Apply(float t)
    {
        // Crece muy rápido al principio y se frena al final, como una onda que pierde fuerza.
        float growth = 1f - Mathf.Pow(1f - t, 3f);
        transform.localScale = Vector3.one * (radius * 2f * growth); // la esfera de Unity mide 1 de diámetro

        Color faded = color;
        faded.a = color.a * (1f - t);
        block.SetColor(BaseColor, faded);
        rend.SetPropertyBlock(block);

        if (flash != null) flash.intensity = flashIntensity * (1f - t);
    }
}
