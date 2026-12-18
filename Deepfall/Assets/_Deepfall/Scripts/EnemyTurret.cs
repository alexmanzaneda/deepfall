using UnityEngine;

// Enemigo 2: erizo-mina. Está anclado al fondo y no se mueve; cuando la nave entra en su
// alcance, carga (el ojo crece y se pone del color de peligro) y le dispara.
[RequireComponent(typeof(Health))]
public class EnemyTurret : MonoBehaviour
{
    public EnemyBullet bulletPrefab;

    [Header("Ataque")]
    [Tooltip("Distancia en Z a la que empieza a disparar")]
    public float range = 55f;

    [Tooltip("Más cerca de esto deja de disparar: el tiro sería imposible de esquivar")]
    public float minRange = 9f;

    [Tooltip("Segundos entre disparos")]
    public float shotInterval = 1.3f;

    [Tooltip("Segundos de aviso antes de cada ráfaga (dentro del intervalo)")]
    public float warningTime = 0.6f;

    [Tooltip("Tiros de cada ráfaga")]
    public int burstCount = 3;

    [Tooltip("Segundos entre los tiros de una misma ráfaga")]
    public float burstGap = 0.15f;

    [Header("Visual")]
    [Tooltip("Cuerpo con las púas: gira despacio")]
    public Transform body;
    [Tooltip("Vacío en el centro que gira para mirar a la nave; el ojo cuelga de él")]
    public Transform aimPivot;
    public Renderer eye;
    public Material calmMaterial;
    public Material warningMaterial;
    public GameObject shotEffect;

    [Header("Sonido (opcional)")]
    public AudioClip shotSound;

    Vector3 eyeScale;
    Vector3 bodyScale;
    float recoil;       // 1 justo al disparar, baja a 0: el cuerpo se hincha y vuelve
    float timer;
    int shotsLeft;      // tiros que quedan de la ráfaga en curso
    float burstTimer;   // segundos desde el último tiro de la ráfaga

    void Awake()
    {
        eyeScale = eye.transform.localScale;
        bodyScale = body.localScale;
    }

    void Update()
    {
        body.Rotate(0f, 25f * Time.deltaTime, 0f, Space.Self);

        // Retroceso: en cada tiro el cuerpo crece un 15 % y vuelve a su tamaño en ~0,15 s.
        recoil = Mathf.MoveTowards(recoil, 0f, 7f * Time.deltaTime);
        body.localScale = bodyScale * (1f + 0.15f * recoil);

        if (!GameManager.IsPlaying || !PlayerTracker.TryGet(out Transform ship))
        {
            ShowCharge(0f);
            return;
        }

        aimPivot.rotation = Quaternion.LookRotation(ship.position - transform.position);

        float ahead = transform.position.z - ship.position.z; // positivo = delante de la nave
        if (ahead > range || ahead < minRange)
        {
            timer = 0f;
            shotsLeft = 0;
            ShowCharge(0f);
            return;
        }

        // En plena ráfaga: el ojo sigue cargado y suelta el resto de tiros seguidos. Cada uno
        // apunta a donde está la nave en ese momento, así que forman una línea que la persigue.
        // El intervalo no corre mientras tanto: empieza a contar cuando acaba la ráfaga.
        if (shotsLeft > 0)
        {
            ShowCharge(1f);
            burstTimer += Time.deltaTime;
            if (burstTimer >= burstGap)
            {
                burstTimer = 0f;
                shotsLeft--;
                Shoot(ship.position);
            }
            return;
        }

        timer += Time.deltaTime;
        // 0 hasta que empieza el aviso, y de 0 a 1 mientras dura.
        ShowCharge(Mathf.Clamp01((timer - (shotInterval - warningTime)) / warningTime));

        if (timer >= shotInterval)
        {
            timer = 0f;
            burstTimer = 0f;
            shotsLeft = burstCount - 1; // el primero sale ahora
            Shoot(ship.position);
        }
    }

    // Los avisos se hacen con tamaño y material, no con MaterialPropertyBlock:
    // ese lo usa HitFlash para el parpadeo y se pisarían.
    void ShowCharge(float charge)
    {
        eye.transform.localScale = eyeScale * (1f + charge * 0.8f);
        eye.sharedMaterial = charge > 0f ? warningMaterial : calmMaterial;
    }

    void Shoot(Vector3 shipPosition)
    {
        Vector3 muzzle = eye.transform.position;
        Vector3 target = PredictPosition(muzzle, shipPosition);
        Instantiate(bulletPrefab, muzzle, Quaternion.LookRotation(target - muzzle));

        recoil = 1f;
        if (shotEffect != null) Instantiate(shotEffect, muzzle, Quaternion.identity);
        Sfx.Play(shotSound);
    }

    // La nave avanza con el raíl mientras el proyectil viaja: si apuntáramos a donde está ahora,
    // el tiro siempre pasaría por detrás. Solo tenemos en cuenta el avance del raíl y no el
    // WASD, para que mover la nave baste para esquivarlo.
    Vector3 PredictPosition(Vector3 from, Vector3 shipPosition)
    {
        Vector3 railVelocity = Vector3.forward * PlayerTracker.RailSpeed;
        Vector3 target = shipPosition;

        // Cuánto tarda el tiro depende de adónde apuntamos, y adónde apuntamos depende de cuánto
        // tarda. Se resuelve por aproximaciones: cada vuelta corrige el error de la anterior.
        for (int i = 0; i < 8; i++)
        {
            float travelTime = Vector3.Distance(from, target) / bulletPrefab.speed;
            target = shipPosition + railVelocity * travelTime;
        }
        return target;
    }
}
