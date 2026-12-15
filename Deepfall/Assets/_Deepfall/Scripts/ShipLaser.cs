using UnityEngine;
using UnityEngine.InputSystem;

// Dispara el láser con el clic izquierdo, hacia donde apunta el ratón.
// Mejora con GameSession.LaserLevel: 1 = un rayo, 2 = dos rayos, 3 = dos rayos más potentes.
[RequireComponent(typeof(ShipAim))]
public class ShipLaser : MonoBehaviour
{
    [Tooltip("Prefab del proyectil")]
    public LaserBolt boltPrefab;

    [Tooltip("Segundos entre disparos mientras se mantiene el botón")]
    public float cooldown = 0.16f;

    [Tooltip("Distancia del centro de la nave a la que aparece el rayo")]
    public float muzzleDistance = 1.8f;

    [Header("Mejoras del láser")]
    [Tooltip("Separación entre los dos rayos a partir del nivel 2")]
    public float doubleSpacing = 1f;

    [Tooltip("Daño de cada rayo en el nivel 3")]
    public int poweredDamage = 2;

    [Tooltip("Tamaño de cada rayo en el nivel 3: se tiene que notar que es más potente")]
    public float poweredScale = 1.6f;

    ShipAim aim;
    float nextShotTime;

    void Awake()
    {
        aim = GetComponent<ShipAim>();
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
        Vector3 direction = (aim.FindTarget() - transform.position).normalized;
        Vector3 muzzle = transform.position + direction * muzzleDistance;
        Quaternion rotation = Quaternion.LookRotation(direction);

        if (GameSession.LaserLevel <= 1)
        {
            SpawnBolt(muzzle, rotation);
        }
        else
        {
            // Dos rayos paralelos. rotation * right = la derecha vista desde la dirección de tiro.
            Vector3 offset = rotation * Vector3.right * (doubleSpacing * 0.5f);
            SpawnBolt(muzzle + offset, rotation);
            SpawnBolt(muzzle - offset, rotation);
        }
    }

    void SpawnBolt(Vector3 position, Quaternion rotation)
    {
        // Sin padre: el rayo vive en el mundo, así no copia el movimiento del raíl ni de la nave.
        LaserBolt bolt = Instantiate(boltPrefab, position, rotation);

        // Cambiamos el rayo que acaba de nacer, no el prefab: al perder la mejora no hay
        // que deshacer nada.
        if (GameSession.LaserLevel >= 3)
        {
            bolt.damage = poweredDamage;
            bolt.transform.localScale *= poweredScale;
        }
    }
}
