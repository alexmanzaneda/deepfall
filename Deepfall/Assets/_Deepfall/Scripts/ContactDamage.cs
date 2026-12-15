using UnityEngine;

// Marca un objeto que hace daño a la nave al tocarla: enemigos, rocas, proyectiles enemigos...
// Quien detecta el contacto es la nave (PlayerHealth); esto solo dice cuánto daño hace.
public class ContactDamage : MonoBehaviour
{
    [Tooltip("Puntos de escudo que quita al tocar la nave")]
    public int damage = 20;

    [Tooltip("Si está marcado, el objeto se destruye al tocar la nave (proyectiles)")]
    public bool destroyOnHit;

    [Tooltip("Efecto que aparece al destruirse contra la nave")]
    public GameObject hitEffect;

    public void OnHitPlayer()
    {
        if (!destroyOnHit) return;

        if (hitEffect != null)
            Instantiate(hitEffect, transform.position, Quaternion.identity);
        Destroy(gameObject);
    }
}
