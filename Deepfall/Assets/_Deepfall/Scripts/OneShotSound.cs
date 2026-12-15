using UnityEngine;

// Reproduce un sonido suelto aunque quien lo pide se destruya justo después (un ítem, un enemigo).
// No usamos AudioSource.PlayClipAtPoint porque crea un sonido 3D fijo en el mundo: la cámara
// avanza sin parar, se alejaría de él y casi no se oiría.
public static class OneShotSound
{
    public static void Play(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return; // sonido sin asignar: no pasa nada

        var go = new GameObject("Sound_" + clip.name);
        var source = go.AddComponent<AudioSource>();
        source.clip = clip;
        source.volume = volume;
        source.spatialBlend = 0f; // 0 = sonido 2D, se oye igual desde cualquier distancia
        source.Play();
        Object.Destroy(go, clip.length);
    }
}
