using UnityEngine;

// Enemigo 2: erizo-mina. Está anclado al fondo y no se mueve; cuando la nave entra en su
// alcance, carga (el ojo crece y se pone del color de peligro) y le dispara.
[RequireComponent(typeof(Health))]
public class EnemyTurret : MonoBehaviour
{
    public EnemyBullet bulletPrefab;

    [Header("Ataque")]
    [Tooltip("Distancia en Z a la que empieza a disparar")]
    public float range = 45f;

    [Tooltip("Más cerca de esto deja de disparar: el tiro sería imposible de esquivar")]
    public float minRange = 9f;

    [Tooltip("Segundos entre disparos")]
    public float shotInterval = 1.3f;

    [Tooltip("Segundos de aviso antes de cada disparo (dentro del intervalo)")]
    public float warningTime = 0.6f;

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
    float timer;

    void Awake() => eyeScale = eye.transform.localScale;

    void Update()
    {
        body.Rotate(0f, 25f * Time.deltaTime, 0f, Space.Self);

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
            ShowCharge(0f);
            return;
        }

        timer += Time.deltaTime;
        // 0 hasta que empieza el aviso, y de 0 a 1 mientras dura.
        ShowCharge(Mathf.Clamp01((timer - (shotInterval - warningTime)) / warningTime));

        if (timer >= shotInterval)
        {
            timer = 0f;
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

        if (shotEffect != null) Instantiate(shotEffect, muzzle, Quaternion.identity);
        OneShotSound.Play(shotSound);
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
