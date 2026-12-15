using System;
using UnityEngine;

// Escudo de la nave. Detecta lo que la toca y, si hace daño (ContactDamage), baja el escudo.
// Cuando llega a 0 avisa a GameManager, que decide si quedan vidas.
[RequireComponent(typeof(Rigidbody))]
public class PlayerHealth : MonoBehaviour
{
    public int maxShield = 100;

    [Tooltip("Segundos sin recibir daño después de un golpe")]
    public float hitInvulnerability = 1.2f;

    [Tooltip("Parte visual de la nave: parpadea al recibir daño")]
    public GameObject model;

    [Tooltip("Chispas en el punto del golpe")]
    public GameObject hitEffect;
    public GameObject explosionEffect;

    public int Shield { get; private set; }
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    public event Action ShieldChanged;

    float invulnerableUntil;
    float blinkUntil;
    Collider ownCollider;

    void Awake()
    {
        Shield = maxShield;
        ownCollider = GetComponent<Collider>();
    }

    void Update()
    {
        // Encendido y apagado 12 veces por segundo mientras dura el parpadeo.
        bool hidden = Time.time < blinkUntil && Mathf.Repeat(Time.time * 12f, 1f) < 0.4f;
        model.SetActive(!hidden);
    }

    // Enter: el primer contacto. Stay: sigue tocando (por ejemplo, rozando una roca);
    // en ese caso vuelve a hacer daño cuando se acaba la invulnerabilidad.
    void OnTriggerEnter(Collider other) => CheckHit(other);
    void OnTriggerStay(Collider other) => CheckHit(other);

    void CheckHit(Collider other)
    {
        var source = other.GetComponentInParent<ContactDamage>();
        if (source == null || IsInvulnerable || !GameManager.IsPlaying) return;

        if (hitEffect != null)
            Instantiate(hitEffect, ContactPoint(other), Quaternion.identity);
        source.OnHitPlayer();
        TakeDamage(source.damage);
    }

    // Los triggers no dicen en qué punto se han tocado. ComputePenetration calcula hacia dónde
    // habría que mover la nave para separarla del otro: el golpe está justo en el lado contrario.
    Vector3 ContactPoint(Collider other)
    {
        bool touching = Physics.ComputePenetration(
            ownCollider, transform.position, transform.rotation,
            other, other.transform.position, other.transform.rotation,
            out Vector3 separation, out _);
        return touching ? transform.position - separation * 1.2f : transform.position;
    }

    public void TakeDamage(int amount)
    {
        if (IsInvulnerable || Shield <= 0 || !GameManager.IsPlaying) return;

        Shield = Mathf.Max(0, Shield - amount);
        ShieldChanged?.Invoke();
        CameraShake.Shake(0.35f, 0.3f);

        if (Shield == 0)
        {
            Die();
            return;
        }
        Sfx.Play(Sfx.Bank.shipHurt);
        blinkUntil = Time.time + hitInvulnerability;
        AddInvulnerability(hitInvulnerability);
    }

    // Recupera escudo (Supply Ring).
    public void Heal(int amount)
    {
        if (Shield <= 0) return;
        Shield = Mathf.Min(maxShield, Shield + amount);
        ShieldChanged?.Invoke();
    }

    // También la usa el barrel roll. Nunca acorta una invulnerabilidad más larga.
    public void AddInvulnerability(float seconds)
    {
        invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
    }

    void Die()
    {
        if (explosionEffect != null)
            Instantiate(explosionEffect, transform.position, Quaternion.identity);
        CameraShake.Shake(0.8f, 0.6f);
        Sfx.Play(Sfx.Bank.shipExplosion);

        // Avisamos antes de desactivar la nave: un objeto inactivo deja de ejecutar sus scripts.
        GameManager.Instance.PlayerDied();
        gameObject.SetActive(false);
    }
}
