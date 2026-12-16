using UnityEngine;

// Balanceo suave, como algo que flota en el agua: la nave y la cámara del menú.
// Cada eje usa un ritmo distinto para que el movimiento no se note repetido.
public class Floater : MonoBehaviour
{
    [Tooltip("Cuánto se desplaza en cada eje, en unidades")]
    public Vector3 move = new Vector3(0.2f, 0.25f, 0f);
    [Tooltip("Cuánto gira en cada eje, en grados")]
    public Vector3 turn = new Vector3(2f, 3f, 4f);
    public float speed = 0.8f;

    Vector3 startPosition;
    Quaternion startRotation;

    void Start()
    {
        startPosition = transform.localPosition;
        startRotation = transform.localRotation;
    }

    void Update()
    {
        float t = Time.time * speed;
        var wave = new Vector3(Mathf.Sin(t * 0.7f), Mathf.Sin(t), Mathf.Sin(t * 0.5f + 1f));
        transform.localPosition = startPosition + Vector3.Scale(move, wave);
        transform.localRotation = startRotation * Quaternion.Euler(Vector3.Scale(turn, new Vector3(wave.y, wave.z, wave.x)));
    }
}
