using UnityEngine;

// Enemigo 1: criatura que deriva flotando alrededor del punto donde se colocó en el nivel.
public class EnemyDrift : MonoBehaviour
{
    [Tooltip("Cuánto se aleja de su punto de origen en X e Y")]
    public Vector2 amplitude = new Vector2(2f, 1.5f);

    [Tooltip("Velocidad del balanceo en X e Y")]
    public Vector2 frequency = new Vector2(0.7f, 1.1f);

    Vector3 origin;
    float phase;

    void Start()
    {
        origin = transform.position;
        // Cada una empieza en un punto distinto del balanceo. Sale de su posición (no es
        // aleatorio) para que el nivel sea siempre igual.
        phase = origin.z * 0.37f;
    }

    void Update()
    {
        float t = Time.timeSinceLevelLoad + phase;
        transform.position = origin + new Vector3(
            Mathf.Sin(t * frequency.x) * amplitude.x,
            Mathf.Sin(t * frequency.y) * amplitude.y, 0f);
    }
}
