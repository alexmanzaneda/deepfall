using UnityEngine;

// Hace que un enemigo suelte un ítem al morir. Qué suelta se elige en el Inspector, enemigo a
// enemigo y sin azar: el nivel es fijo y el jugador puede aprendérselo.
[RequireComponent(typeof(Health))]
public class ItemDrop : MonoBehaviour
{
    [Tooltip("Ítem que suelta al morir. Vacío = no suelta nada")]
    public ItemPickup itemPrefab;

    Health health;

    void Awake() => health = GetComponent<Health>();
    void OnEnable() => health.Died += Drop;
    void OnDisable() => health.Died -= Drop;

    void Drop()
    {
        if (itemPrefab != null)
            Instantiate(itemPrefab, transform.position, Quaternion.identity);
    }
}
