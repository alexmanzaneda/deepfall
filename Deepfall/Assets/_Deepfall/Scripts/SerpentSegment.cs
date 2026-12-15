using System;
using UnityEngine;

// Una pieza del cuerpo de la serpiente (también la cabeza). Es coraza: para los rayos, pero no
// quita vida al boss. La vida solo está en el núcleo, que es otro objeto con su Health.
//
// Implementa IDamageable aunque no reciba daño para poder responder al impacto (un destello
// apagado y un sonido): así el jugador entiende que ahí no hay que disparar.
public class SerpentSegment : MonoBehaviour, IDamageable
{
    [Tooltip("Partes que brillan: su color lo decide SerpentBody en cada frame")]
    public Renderer[] glowParts;

    [Tooltip("Partes que destellan cuando un rayo da en la coraza")]
    public Renderer[] armorParts;

    [Tooltip("Placa del lomo: salta al empezar la segunda fase y deja ver el interior brillante")]
    public GameObject plate;

    [Tooltip("Color del destello de la coraza. Es apagado a propósito: el blanco es para el núcleo")]
    public Color armorFlash = new Color(0.35f, 0.45f, 0.65f);

    public event Action ArmorHit;

    const float FlashTime = 0.07f;
    static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    MaterialPropertyBlock glowBlock;
    MaterialPropertyBlock flashBlock;
    Collider[] colliders;
    float flashLeft;

    void Awake()
    {
        // Como en HitFlash: el bloque cambia el color de este objeto sin tocar el material,
        // que es el mismo para todos los segmentos.
        glowBlock = new MaterialPropertyBlock();
        flashBlock = new MaterialPropertyBlock();
        flashBlock.SetColor(BaseColor, armorFlash);
        colliders = GetComponentsInChildren<Collider>();
    }

    void Update()
    {
        if (flashLeft <= 0f) return;
        flashLeft -= Time.deltaTime;
        if (flashLeft <= 0f) SetArmorBlock(null); // null = vuelve al color del material
    }

    public void TakeDamage(int amount)
    {
        if (flashLeft <= 0f) SetArmorBlock(flashBlock);
        flashLeft = FlashTime;
        ArmorHit?.Invoke();
    }

    public void SetGlow(Color color)
    {
        glowBlock.SetColor(BaseColor, color);
        foreach (var part in glowParts) part.SetPropertyBlock(glowBlock);
    }

    // Sin colliders ni hace daño ni recibe rayos: se usa en la entrada y en la muerte.
    public void SetSolid(bool solid)
    {
        foreach (var col in colliders)
            if (col != null) col.enabled = solid; // el del núcleo puede estar ya destruido
    }

    public void BreakPlate(GameObject effect)
    {
        if (plate == null || !plate.activeSelf) return;
        plate.SetActive(false);
        Instantiate(effect, plate.transform.position, Quaternion.identity);
    }

    public void Explode(GameObject effect)
    {
        Instantiate(effect, transform.position, transform.rotation);
        gameObject.SetActive(false);
    }

    void SetArmorBlock(MaterialPropertyBlock block)
    {
        foreach (var part in armorParts) part.SetPropertyBlock(block);
    }
}
