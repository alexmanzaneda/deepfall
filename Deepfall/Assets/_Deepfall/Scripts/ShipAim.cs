using UnityEngine;
using UnityEngine.InputSystem;

// Hace que la nave apunte hacia la retícula.
// La retícula es un punto de la pantalla (2D): con ratón, el cursor; con stick, un punto
// alrededor de la nave. Lanzamos un rayo desde la cámara que pasa por ese píxel y cogemos
// un punto del rayo a cierta distancia. Ese punto 3D es el "punto de mira", y la nave gira
// para mirar hacia él.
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

    [Header("Apuntar con stick")]
    [Tooltip("Hasta dónde llega la retícula desde el frente de la nave con el stick al máximo, " +
             "en fracción de la altura de la pantalla")]
    public float stickReach = 0.35f;

    [Tooltip("Lo rápido que la retícula sigue al stick. Más alto = más nerviosa")]
    public float stickFollow = 14f;

    // Píxel de la pantalla donde está la retícula. El HUD dibuja la retícula ahí.
    public Vector2 ScreenPoint { get; private set; }

    const float MinAhead = 2f;

    Camera cam;

    void Start()
    {
        // Camera.main busca la cámara con la etiqueta "MainCamera".
        // La guardamos una vez en lugar de buscarla en cada frame.
        cam = Camera.main;
        // Sin ratón, la retícula empieza delante de la nave y no en la esquina (0,0)
        ScreenPoint = cam.WorldToScreenPoint(transform.position + Vector3.forward * aimDistance);
    }

    // LateUpdate se ejecuta después de todos los Update del frame.
    // Así apuntamos cuando el raíl y la nave ya se han movido en este frame.
    void LateUpdate()
    {
        // 1. Píxel de la retícula: (0,0) es la esquina inferior izquierda
        bool useStick = ShipInput.AimingWithStick || Mouse.current == null;
        ScreenPoint = useStick ? StickScreenPoint() : Mouse.current.position.ReadValue();

        // 2. Rayo que sale de la cámara y atraviesa la pantalla en ese píxel
        Ray ray = cam.ScreenPointToRay(ScreenPoint);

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

    // Con el stick, la retícula se coloca alrededor del punto que la nave tiene justo delante:
    // stick suelto = disparar recto; stick a un lado = apuntar hacia ese lado.
    // Va relativa a la nave (y no al centro de la pantalla) para que al moverse no se pierda.
    Vector2 StickScreenPoint()
    {
        Vector3 ahead = transform.position + Vector3.forward * aimDistance;
        Vector2 center = cam.WorldToScreenPoint(ahead);
        Vector2 target = center + ShipInput.AimStick * (stickReach * Screen.height);

        // Que no se salga de la pantalla
        target.x = Mathf.Clamp(target.x, 0f, Screen.width);
        target.y = Mathf.Clamp(target.y, 0f, Screen.height);

        // Acercamiento suave, como el movimiento de la nave: sin saltos aunque el stick dé un tirón
        return Vector2.Lerp(ScreenPoint, target, stickFollow * Time.deltaTime);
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
