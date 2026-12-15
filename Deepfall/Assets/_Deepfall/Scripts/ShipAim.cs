using UnityEngine;
using UnityEngine.InputSystem;

// Hace que la nave apunte hacia donde está el ratón.
// Idea: el ratón está en la pantalla (2D), así que lanzamos un rayo desde la cámara
// que pasa por el píxel del cursor y cogemos un punto de ese rayo a cierta distancia.
// Ese punto 3D es el "punto de mira", y la nave gira para mirar hacia él.
public class ShipAim : MonoBehaviour
{
    [Tooltip("Distancia desde la cámara a la que se coloca el punto de mira")]
    public float aimDistance = 40f;

    [Tooltip("Lo rápido que la nave gira hacia el punto de mira")]
    public float rotationSpeed = 10f;

    // Otros scripts (por ejemplo el láser) podrán leer hacia dónde se apunta.
    // "private set" = cualquiera puede leerlo, pero solo este script lo cambia.
    public Vector3 AimPoint { get; private set; }

    [Tooltip("Hasta qué distancia busca FindTarget un blanco debajo del cursor")]
    public float maxTargetDistance = 120f;

    const float MinAhead = 2f;

    Camera cam;

    void Start()
    {
        // Camera.main busca la cámara con la etiqueta "MainCamera".
        // La guardamos una vez en lugar de buscarla en cada frame.
        cam = Camera.main;
    }

    // LateUpdate se ejecuta después de todos los Update del frame.
    // Así apuntamos cuando el raíl y la nave ya se han movido en este frame.
    void LateUpdate()
    {
        if (Mouse.current == null) return; // no hay ratón conectado

        // 1. Posición del ratón en píxeles: (0,0) es la esquina inferior izquierda
        Vector2 mousePos = Mouse.current.position.ReadValue();

        // 2. Rayo que sale de la cámara y atraviesa la pantalla en ese píxel
        Ray ray = cam.ScreenPointToRay(mousePos);

        // 3. Punto de ese rayo a 'aimDistance' unidades de la cámara
        AimPoint = ray.GetPoint(aimDistance);

        // 4. Rotación que hace que el eje Z (el morro) mire hacia el punto de mira
        Vector3 direction = AimPoint - transform.position;
        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);

        // Giro suave: Slerp es el Lerp de las rotaciones
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation,
                                              rotationSpeed * Time.deltaTime);

        // Línea roja visible solo en la vista Scene, para depurar
        Debug.DrawLine(transform.position, AimPoint, Color.red);
    }

    // Punto al que hay que disparar para dar a lo que se ve debajo del cursor.
    // Cámara y nave están en sitios distintos: si hay algo sólido bajo el cursor, es ese punto;
    // si no hay nada (o queda detrás del morro), es el punto de mira.
    public Vector3 FindTarget()
    {
        Vector3 origin = cam.transform.position;
        bool found = Physics.Raycast(origin, AimPoint - origin, out RaycastHit hit, maxTargetDistance,
                                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        return found && hit.point.z > transform.position.z + MinAhead ? hit.point : AimPoint;
    }
}
