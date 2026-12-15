using UnityEngine;

// Proyectil enemigo. Solo avanza y caduca: del daño se encarga ContactDamage.
[RequireComponent(typeof(Rigidbody), typeof(ContactDamage))]
public class EnemyBullet : MonoBehaviour
{
    public float speed = 18f;
    public float lifetime = 5f;

    Rigidbody rb;

    void Awake() => rb = GetComponent<Rigidbody>();
    void Start() => Destroy(gameObject, lifetime);
    void FixedUpdate() => rb.MovePosition(rb.position + transform.forward * speed * Time.fixedDeltaTime);
}
