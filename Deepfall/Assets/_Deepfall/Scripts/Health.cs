using System;
using UnityEngine;

// Vida de cualquier enemigo, boss incluido. La nave no usa este script, sino PlayerHealth,
// porque tiene reglas propias (invulnerabilidad, vidas...).
public class Health : MonoBehaviour, IDamageable
{
    [Tooltip("Puntos de vida iniciales")]
    public int maxHealth = 3;

    [Tooltip("Efecto de partículas que aparece al morir")]
    public GameObject deathEffect;

    [Header("Sonido (vacío = el genérico de los enemigos)")]
    public AudioClip hurtSound;
    public AudioClip deathSound;

    public int Current { get; private set; }

    // Mientras sea true, el daño no le afecta (por ejemplo, el boss antes de empezar el combate)
    public bool Invulnerable { get; set; }

    // Eventos: otros scripts se apuntan para reaccionar (parpadeo, soltar ítems, victoria...)
    // sin que Health tenga que conocerlos.
    public event Action Damaged;
    public event Action Died;

    void Awake()
    {
        Current = maxHealth;
    }

    public void TakeDamage(int amount)
    {
        if (Invulnerable || Current <= 0) return;

        Current = Mathf.Max(0, Current - amount);
        Damaged?.Invoke();

        if (Current == 0) Die();
        else Sfx.Play(hurtSound != null ? hurtSound : Sfx.Bank.enemyHurt);
    }

    void Die()
    {
        if (deathEffect != null)
            Instantiate(deathEffect, transform.position, Quaternion.identity);
        Sfx.Play(deathSound != null ? deathSound : Sfx.Bank.enemyDeath);

        // Solo los enemigos (y el núcleo del boss) llevan Health: la nave usa PlayerHealth.
        // Si la nave ya ha muerto no cuenta: LoseLife ya ha devuelto los hits al checkpoint, y una
        // bomba que aún vuela los volvería a subir.
        if (GameManager.IsPlaying)
        {
            GameSession.Hits++;
            GameManager.Instance.hud.Refresh();
        }

        Died?.Invoke();
        Destroy(gameObject);
    }
}
