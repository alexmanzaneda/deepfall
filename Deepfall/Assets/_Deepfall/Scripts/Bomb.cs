using System.Collections.Generic;
using UnityEngine;

// Bomba en vuelo. Avanza recta y explota al chocar con algo sólido o al acabarse su tiempo.
// La explosión daña todo lo que haya dentro de una esfera, no solo lo que ha tocado.
[RequireComponent(typeof(Rigidbody))]
public class Bomb : MonoBehaviour
{
    public float speed = 45f;

    [Tooltip("Segundos hasta que explota sola si no choca")]
    public float lifetime = 1.4f;

    [Tooltip("Radio de la explosión")]
    public float radius = 9f;

    [Tooltip("Daño a cada enemigo alcanzado (un disparo de láser hace 1)")]
    public int damage = 10;

    [Tooltip("Efecto de la explosión. Se escala con el radio, así la onda enseña el alcance real")]
    public GameObject explosionEffect;

    [Tooltip("Efecto de cada proyectil enemigo destruido")]
    public GameObject bulletEffect;

    Rigidbody rb;
    float explodeTime;
    bool exploded;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        explodeTime = Time.time + lifetime;
    }

    void FixedUpdate()
    {
        rb.MovePosition(rb.position + transform.forward * speed * Time.fixedDeltaTime);
        if (Time.time >= explodeTime) Explode();
    }

    void OnTriggerEnter(Collider other)
    {
        // Mismo criterio que el láser: ignoramos la nave y los triggers (ítems, proyectiles...).
        if (other.CompareTag("Player") || other.isTrigger) return;
        Explode();
    }

    void Explode()
    {
        // Puede chocar con dos cosas en el mismo paso de física: solo explota una vez.
        if (exploded) return;
        exploded = true;

        DamageArea();

        if (explosionEffect != null)
        {
            var effect = Instantiate(explosionEffect, transform.position, Quaternion.identity);
            effect.transform.localScale = Vector3.one * radius;
            Destroy(effect, 3f);
        }
        CameraShake.Shake(0.7f, 0.5f);
        Sfx.Play(Sfx.Bank.bombExplosion);
        Destroy(gameObject);
    }

    void DamageArea()
    {
        // OverlapSphere devuelve COLLIDERS, no enemigos: uno con varios colliders sale repetido.
        // Un HashSet no admite repetidos y Add devuelve false si el elemento ya estaba, así
        // que sirve para dañar a cada uno una sola vez.
        var alreadyHit = new HashSet<object>();

        // Collide: aquí sí queremos los triggers, porque los proyectiles enemigos lo son.
        foreach (var col in Physics.OverlapSphere(transform.position, radius,
                     Physics.AllLayers, QueryTriggerInteraction.Collide))
        {
            var bullet = col.GetComponentInParent<EnemyBullet>();
            if (bullet != null)
            {
                if (alreadyHit.Add(bullet)) DestroyBullet(bullet);
                continue;
            }

            var target = col.GetComponentInParent<IDamageable>();
            if (target == null) continue;

            // Un enemigo por segmentos puede tener muchos IDamageable que comparten una misma
            // barra de vida (Health). Lo que no se puede repetir es la barra de vida.
            var health = col.GetComponentInParent<Health>();
            object key = health != null ? health : target;
            if (alreadyHit.Add(key)) target.TakeDamage(damage);
        }
    }

    void DestroyBullet(EnemyBullet bullet)
    {
        if (bulletEffect != null)
            Instantiate(bulletEffect, bullet.transform.position, Quaternion.identity);
        Destroy(bullet.gameObject);
    }
}
