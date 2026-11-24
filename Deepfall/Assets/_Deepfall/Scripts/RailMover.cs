using UnityEngine;

// Hace avanzar el raíl en línea recta por el eje Z del mundo.
// Todo lo que cuelga de él en la jerarquía (cámara y nave) avanza también,
// porque la posición de un hijo es relativa a la de su padre.
public class RailMover : MonoBehaviour
{
    [Tooltip("Velocidad de avance, en unidades por segundo")]
    public float speed = 10f;

    void Update()
    {
        // Time.deltaTime = segundos desde el frame anterior.
        // Multiplicar por él hace que la velocidad sea la misma a 30 o a 144 FPS.
        transform.Translate(Vector3.forward * speed * Time.deltaTime, Space.World);
    }
}
