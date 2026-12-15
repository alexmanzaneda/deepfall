using UnityEngine;

// Efectos de sonido. Uso: Sfx.Play(Sfx.Bank.laser) o Sfx.Play(Sfx.Bank.laser, 0.5f)
//
// Un AudioSource es un "altavoz". Si lo llevara cada objeto, al destruirse el enemigo se
// cortaría su propio sonido de muerte. Por eso hay un grupo fijo de altavoces (voces) en un
// objeto que se crea solo la primera vez y sobrevive a los cambios de escena.
public class Sfx : MonoBehaviour
{
    const int VoiceCount = 16;

    // Volumen general. Deja margen para que efectos y música juntos no pasen del máximo (1).
    const float MasterVolume = 0.8f;

    // Copias del mismo sonido que pueden oírse a la vez; la siguiente sustituye a la más antigua.
    const int MaxSameClip = 4;

    // El mismo sonido lanzado dos veces casi a la vez (disparo doble, bomba que mata a cinco
    // enemigos) no suena "más", solo satura: la segunda se ignora.
    const float MinGap = 0.05f;

    static Sfx instance;
    static SoundBank bank;

    AudioSource[] voices;
    float[] startTimes;

    public static SoundBank Bank
    {
        get
        {
            if (bank == null) bank = Resources.Load<SoundBank>("SoundBank");
            // Si falta el asset, uno vacío: todos los clips son null y el juego va en silencio.
            if (bank == null) bank = ScriptableObject.CreateInstance<SoundBank>();
            return bank;
        }
    }

    // pitchVariation: cada vez suena un poco más grave o agudo, para que los sonidos que se
    // repiten mucho no cansen. Las melodías cortas usan 0 para no desafinar.
    public static void Play(AudioClip clip, float volume = 1f, float pitchVariation = 0.06f)
    {
        if (clip == null) return;
        if (instance == null) instance = Create();
        instance.PlayVoice(clip, volume, pitchVariation);
    }

    static Sfx Create()
    {
        var go = new GameObject("Sfx");
        DontDestroyOnLoad(go);

        var sfx = go.AddComponent<Sfx>();
        sfx.voices = new AudioSource[VoiceCount];
        sfx.startTimes = new float[VoiceCount];
        for (int i = 0; i < VoiceCount; i++)
        {
            sfx.voices[i] = go.AddComponent<AudioSource>();
            sfx.voices[i].playOnAwake = false;
        }
        return sfx;
    }

    void PlayVoice(AudioClip clip, float volume, float pitchVariation)
    {
        // unscaledTime: los botones del menú de pausa también tienen que sonar
        float now = Time.unscaledTime;
        int free = -1, oldest = 0, oldestSame = -1;
        int playing = 0, same = 0;

        for (int i = 0; i < VoiceCount; i++)
        {
            if (!voices[i].isPlaying)
            {
                free = i;
                continue;
            }
            playing++;
            if (startTimes[i] < startTimes[oldest]) oldest = i;

            if (voices[i].clip != clip) continue;
            if (now - startTimes[i] < MinGap) return;
            same++;
            if (oldestSame < 0 || startTimes[i] < startTimes[oldestSame]) oldestSame = i;
        }

        int chosen = same >= MaxSameClip ? oldestSame : free >= 0 ? free : oldest;
        AudioSource voice = voices[chosen];
        voice.clip = clip;
        voice.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);

        // Cuantas más voces suenan, más floja entra la nueva: la suma no llega a distorsionar.
        voice.volume = MasterVolume * volume / Mathf.Sqrt(1f + 0.25f * playing);
        voice.Play();
        startTimes[chosen] = now;
    }
}
