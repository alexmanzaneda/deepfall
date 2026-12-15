using System.Collections;
using UnityEngine;

// Hace que un enemigo parpadee en blanco al recibir daño.
[RequireComponent(typeof(Health))]
public class HitFlash : MonoBehaviour
{
    public Color flashColor = Color.white;
    public float duration = 0.08f;

    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    Health health;
    Renderer[] renderers;
    MaterialPropertyBlock block;
    Coroutine routine;

    void Awake()
    {
        health = GetComponent<Health>();
        renderers = GetComponentsInChildren<Renderer>();

        // Un MaterialPropertyBlock cambia el color solo de este objeto.
        // Si cambiáramos el material, parpadearían todos los enemigos que lo comparten.
        block = new MaterialPropertyBlock();
        block.SetColor(BaseColor, flashColor);
    }

    void OnEnable() => health.Damaged += Flash;
    void OnDisable() => health.Damaged -= Flash;

    void Flash()
    {
        if (routine != null) StopCoroutine(routine);
        routine = StartCoroutine(FlashRoutine());
    }

    // Una corrutina puede esperar a mitad de método sin parar el juego.
    IEnumerator FlashRoutine()
    {
        foreach (var r in renderers) r.SetPropertyBlock(block);
        yield return new WaitForSeconds(duration);
        foreach (var r in renderers) r.SetPropertyBlock(null); // null = vuelve al material
    }
}
