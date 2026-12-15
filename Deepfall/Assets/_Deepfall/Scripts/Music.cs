using System.Collections.Generic;
using UnityEngine;

// Música de fondo en bucle. Uso: Music.Play(Sfx.Bank.musicLevel); Music.Play(null) = silencio.
//
// Cada pista tiene su propio AudioSource. En cada frame, el volumen de la pista actual sube
// poco a poco y el de las demás baja: eso es la transición. Como el objeto sobrevive a los
// cambios de escena, al morir la música sigue por donde iba en vez de empezar otra vez.
public class Music : MonoBehaviour
{
    const float Volume = 0.5f;
    const float PausedVolume = 0.2f;
    const float FadeTime = 1.5f; // segundos para pasar de silencio a volumen máximo

    static Music instance;

    readonly List<AudioSource> tracks = new List<AudioSource>();
    AudioClip current;

    public static void Play(AudioClip clip)
    {
        if (instance == null)
        {
            var go = new GameObject("Music");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<Music>();
        }
        instance.SetCurrent(clip);
    }

    void SetCurrent(AudioClip clip)
    {
        current = clip;
        if (clip == null) return;

        var track = tracks.Find(t => t.clip == clip);
        if (track == null)
        {
            track = gameObject.AddComponent<AudioSource>();
            track.clip = clip;
            track.loop = true;
            track.volume = 0f;
            tracks.Add(track);
        }
        if (!track.isPlaying) track.Play();
    }

    void Update()
    {
        // Tiempo sin escalar, para que el volumen también cambie con el juego en pausa.
        // El tope evita un salto de volumen en el frame de carga de una escena, que es muy largo.
        float step = Volume / FadeTime * Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float currentVolume = Time.timeScale == 0f ? PausedVolume : Volume;

        foreach (var track in tracks)
        {
            float target = track.clip == current ? currentVolume : 0f;
            track.volume = Mathf.MoveTowards(track.volume, target, step);
            if (track.volume == 0f && track.clip != current) track.Stop();
        }
    }
}
