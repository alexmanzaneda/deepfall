using UnityEngine;
using UnityEngine.InputSystem;

// Dispara el láser con el clic izquierdo, hacia donde apunta el ratón.
[RequireComponent(typeof(ShipAim))]
public class ShipLaser : MonoBehaviour
{
    [Tooltip("Prefab del proyectil")]
    public LaserBolt boltPrefab;

    [Tooltip("Segundos entre disparos mientras se mantiene el botón")]
    public float cooldown = 0.16f;

    [Tooltip("Distancia del centro de la nave a la que aparece el rayo")]
    public float muzzleDistance = 1.8f;

    [Tooltip("Hasta qué distancia se busca un blanco debajo del cursor")]
    public float maxAimDistance = 120f;

    ShipAim aim;
    Camera cam;
    float nextShotTime;

    void Awake()
    {
        aim = GetComponent<ShipAim>();
    }

    void Start()
    {
        cam = Camera.main;
    }

    void Update()
    {
        if (!GameManager.IsPlaying || Mouse.current == null) return;

        // isPressed (y no wasPressedThisFrame) permite mantener el botón para disparar en ráfaga.
        // El cooldown limita la cadencia: hasta 'nextShotTime' no se puede volver a disparar.
        if (Mouse.current.leftButton.isPressed && Time.time >= nextShotTime)
        {
            nextShotTime = Time.time + cooldown;
            Fire();
        }
    }

    public void Fire()
    {
        Vector3 direction = (GetTarget() - transform.position).normalized;
        Vector3 muzzle = transform.position + direction * muzzleDistance;

        // Sin padre: el rayo vive en el mundo, así no copia el movimiento del raíl ni de la nave.
        Instantiate(boltPrefab, muzzle, Quaternion.LookRotation(direction));
    }

    // Cámara y nave están en sitios distintos, así que no ven el cursor sobre el mismo punto.
    // Si debajo del cursor hay algo sólido, disparamos justo ahí; si no, al punto de mira.
    Vector3 GetTarget()
    {
        Vector3 origin = cam.transform.position;
        Vector3 toAim = aim.AimPoint - origin;

        bool found = Physics.Raycast(origin, toAim, out RaycastHit hit, maxAimDistance,
                                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        // Descartamos lo que quede por detrás del morro: la nave no dispara hacia atrás.
        if (found && hit.point.z > transform.position.z + muzzleDistance) return hit.point;
        return aim.AimPoint;
    }
}
