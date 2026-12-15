using UnityEngine;

// Proyectil del láser. Avanza en línea recta por su eje Z (forward),
// se destruye solo si no choca con nada y, si choca, se destruye al impactar.
//
// Necesita en el mismo objeto:
//   - un Rigidbody marcado como Is Kinematic (lo movemos nosotros, no la gravedad)
//   - un Collider marcado como Is Trigger (queremos saber que ha tocado algo, no rebotar)
// El collider ha de ser más largo que lo que avanza el rayo en un paso de física
// (speed × 0,02 s); si no, puede atravesar enemigos sin detectarlos (efecto túnel).
[RequireComponent(typeof(Rigidbody))]
public class LaserBolt : MonoBehaviour
{
    [Tooltip("Velocidad del proyectil, en unidades por segundo")]
    public float speed = 80f;

    [Tooltip("Segundos que vive el proyectil si no choca con nada")]
    public float lifetime = 2f;

    [Tooltip("Daño que hace al impactar")]
    public int damage = 1;

    [Tooltip("Efecto de partículas que aparece al impactar")]
    public GameObject impactEffect;

    Rigidbody rb;
    bool hasHit;

    void Awake()
    {
        // Guardamos la referencia una vez, en lugar de buscarla en cada paso de física.
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        // Destroy con un segundo parámetro no destruye ya: programa la destrucción
        // para dentro de 'lifetime' segundos. Así ningún rayo se queda vivo para siempre.
        Destroy(gameObject, lifetime);

        // Con disparo doble nacen dos rayos a la vez, pero Sfx ignora el segundo sonido.
        Sfx.Play(Sfx.Bank.laser, 0.7f);
    }

    // FixedUpdate se ejecuta a ritmo fijo (por defecto 50 veces por segundo),
    // al mismo ritmo que la física. Es donde se mueve un Rigidbody.
    void FixedUpdate()
    {
        // Distancia de este paso = dirección × velocidad × tiempo del paso
        Vector3 step = transform.forward * speed * Time.fixedDeltaTime;

        // MovePosition mueve el Rigidbody avisando a la física,
        // que comprueba las colisiones por el camino.
        rb.MovePosition(rb.position + step);
    }

    // Unity llama a este método cuando el trigger del rayo empieza a tocar otro collider.
    void OnTriggerEnter(Collider other)
    {
        // El rayo nace en el morro, dentro del collider de la nave: la ignoramos.
        if (other.CompareTag("Player")) return;

        // Ignoramos los demás triggers (otros rayos, ítems, checkpoints...):
        // solo nos interesan las cosas "sólidas", como enemigos y rocas.
        if (other.isTrigger) return;

        // Destroy no es inmediato: espera al final del frame. Sin esta marca, un rayo que
        // tocara dos colliders a la vez haría daño dos veces.
        if (hasHit) return;
        hasHit = true;

        // El collider puede estar en un hijo del enemigo, por eso buscamos también en los padres.
        // Una roca no es IDamageable: el rayo choca con ella, pero no le hace nada.
        IDamageable target = other.GetComponentInParent<IDamageable>();
        if (target != null) target.TakeDamage(damage);

        if (impactEffect != null)
            Instantiate(impactEffect, transform.position, Quaternion.identity);
        Sfx.Play(Sfx.Bank.impact, 0.7f);

        Destroy(gameObject);
    }
}
