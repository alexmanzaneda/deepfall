using System;
using System.IO;
using UnityEngine;

// "Lienzo" de sonido: una lista de muestras (números de -1 a 1) sobre la que se van sumando
// capas. Un sonido digital es solo eso: la posición del altavoz, miles de veces por segundo.
// Se usa desde SfxRecipes y MusicRecipes.
public class SoundCanvas
{
    public readonly float[] Data;
    public readonly int Rate; // muestras por segundo

    readonly bool loop;
    readonly System.Random rng;

    // loop: lo que se sale por el final continúa por el principio. Así la cola de la última
    // nota suena sobre el inicio y el bucle no tiene corte, sin necesidad de retocarlo.
    // La semilla es fija: al volver a generar sale exactamente el mismo fichero.
    public SoundCanvas(int samples, int rate, int seed, bool loop = false)
    {
        Data = new float[samples];
        Rate = rate;
        this.loop = loop;
        rng = new System.Random(seed);
    }

    public float Random(float min, float max) => min + (float)rng.NextDouble() * (max - min);

    void Add(int index, float value)
    {
        if (loop) index %= Data.Length;
        else if (index >= Data.Length) return;
        Data[index] += value;
    }

    // ==================== formas de onda (fase de 0 a 1) ====================

    public static float Sine(float phase) => Mathf.Sin(phase * 2f * Mathf.PI);

    // Seno recortado con suavidad: más "electrónico", sin los agudos chillones de una onda cuadrada
    public static float Square(float phase) => (float)Math.Tanh(Sine(phase) * 4f);

    // Diente de sierra hecho con 8 armónicos: rico pero sin zumbidos agudos (que sonarían a aire)
    static readonly float[] SawTable = BuildSaw();
    public static float Saw(float phase) => SawTable[(int)(Mathf.Repeat(phase, 1f) * 2047f)];

    static float[] BuildSaw()
    {
        var table = new float[2048];
        for (int i = 0; i < table.Length; i++)
            for (int k = 1; k <= 8; k++)
                table[i] += Mathf.Sin(i / 2047f * 2f * Mathf.PI * k) / k * 0.6f;
        return table;
    }

    // ==================== capas ====================

    // Tono que va de una frecuencia a otra. Es la pieza básica de casi todos los sonidos.
    //   attack: segundos que tarda en llegar al volumen máximo
    //   curve:  cómo se apaga (1 = en línea recta, 4 = golpe seco con cola corta)
    //   fmRatio/fmDepth: otro tono hace vibrar la frecuencia de este (síntesis FM): timbres
    //                    metálicos o de criatura según la proporción entre los dos
    //   tremolo/tremoloDepth: el volumen sube y baja tantas veces por segundo (gruñido)
    public void Tone(Func<float, float> wave, float start, float duration, float from, float to, float gain,
        float attack = 0.004f, float curve = 2f, float fmRatio = 0f, float fmDepth = 0f,
        float tremolo = 0f, float tremoloDepth = 0f)
    {
        int first = (int)(start * Rate), count = (int)(duration * Rate);
        double phase = 0, fmPhase = 0;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            float frequency = from * Mathf.Pow(to / from, t); // el oído percibe el tono en escala exponencial
            fmPhase += frequency * fmRatio / Rate;
            if (fmDepth != 0f) frequency *= 1f + fmDepth * (1f - t) * Sine((float)(fmPhase % 1.0));
            phase += frequency / Rate;

            float volume = gain * Envelope(i, t, attack, curve);
            if (tremolo > 0f) volume *= 1f - tremoloDepth * (0.5f + 0.5f * Sine(tremolo * i / Rate));
            Add(first + i, wave((float)(phase % 1.0)) * volume);
        }
    }

    // Ruido filtrado: explosiones, agua, golpes. "from" y "to" son la frecuencia de corte:
    // por encima de ella el ruido se apaga (grave = lejano y pesado, agudo = chorro o impacto).
    // lowCut quita los graves, para ruidos finos.
    public void Noise(float start, float duration, float from, float to, float gain,
        float attack = 0.002f, float curve = 2f, float lowCut = 0f)
    {
        int first = (int)(start * Rate), count = (int)(duration * Rate);
        float a = 0f, b = 0f, low = 0f;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            float cutoff = from * Mathf.Pow(to / from, t);
            float k = FilterStep(cutoff);

            // Dos filtros seguidos quitan más agudos que uno solo
            a += k * (Random(-1f, 1f) - a);
            b += k * (a - b);
            low += FilterStep(Mathf.Max(lowCut, 1f)) * (b - low);
            float value = lowCut > 0f ? b - low : b;

            // Cuanto más se filtra, menos energía queda: lo compensamos para que 'gain' sea comparable
            float compensation = Mathf.Min(12f, Mathf.Sqrt(Rate * 0.5f / cutoff));
            Add(first + i, value * compensation * gain * Envelope(i, t, attack, curve));
        }
    }

    // Burbujas: cada una es un "blup", un seno corto que sube de tono.
    public void Bubbles(float start, float duration, int count, float minFrequency, float maxFrequency, float gain)
    {
        for (int i = 0; i < count; i++)
        {
            float frequency = Random(minFrequency, maxFrequency);
            Tone(Sine, start + Random(0f, duration), Random(0.04f, 0.11f), frequency, frequency * 1.8f,
                 gain * Random(0.4f, 1f), 0.006f, 1.5f);
        }
    }

    // Volumen a lo largo de la nota: sube en 'attack' segundos y baja hasta 0 exacto al final.
    // Que empiece y acabe en 0 es lo que evita los chasquidos.
    float Envelope(int i, float t, float attack, float curve)
    {
        float rise = Mathf.Clamp01(i / Mathf.Max(1f, attack * Rate));
        return rise * Mathf.Pow(1f - t, curve);
    }

    float FilterStep(float cutoff) => 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Min(cutoff, Rate * 0.45f) / Rate);

    // ==================== efectos sobre todo el lienzo ====================

    // Cada muestra suma una copia de lo que sonó 'delay' segundos antes. Como esa muestra ya
    // llevaba su propio eco, las repeticiones se encadenan cada vez más flojas.
    public void Echo(float delay, float feedback, float mix)
    {
        int offset = (int)(delay * Rate);
        var wet = new float[Data.Length];

        // En un bucle, el eco del final tiene que oírse al principio: hace falta una segunda vuelta,
        // que ya conoce cómo acaba la primera. Si no es un bucle, basta con una.
        for (int pass = 0; pass < (loop ? 2 : 1); pass++)
            for (int i = 0; i < Data.Length; i++)
            {
                int source = i - offset;
                if (source < 0)
                {
                    if (!loop) continue;
                    source += Data.Length;
                }
                wet[i] = (Data[source] + wet[source]) * feedback;
            }
        for (int i = 0; i < Data.Length; i++) Data[i] += wet[i] * mix;
    }

    // Quita agudos a todo: es lo que hace que algo suene "debajo del agua".
    public void LowPass(float cutoff)
    {
        float k = FilterStep(cutoff), state = 0f;
        // En un bucle, la primera vuelta solo prepara el filtro: así empieza en el mismo
        // estado en el que acaba y no hay salto en la unión.
        for (int pass = loop ? 0 : 1; pass < 2; pass++)
            for (int i = 0; i < Data.Length; i++)
            {
                state += k * (Data[i] - state);
                if (pass == 1) Data[i] = state;
            }
    }

    // Saturación suave: aplasta los picos, da cuerpo y "rugosidad".
    public void Drive(float amount)
    {
        for (int i = 0; i < Data.Length; i++) Data[i] = (float)Math.Tanh(Data[i] * amount);
    }

    // Escala todo para que el punto más fuerte sea 'peak'. Por debajo de 1 nunca se distorsiona.
    public static void Normalize(float peak, params SoundCanvas[] channels)
    {
        float max = 0f;
        foreach (var c in channels)
            foreach (float v in c.Data) max = Mathf.Max(max, Mathf.Abs(v));
        if (max <= 0f) return;
        foreach (var c in channels)
            for (int i = 0; i < c.Data.Length; i++) c.Data[i] *= peak / max;
    }

    // Últimos milisegundos hasta 0, por si el eco todavía sonaba al acabar el fichero.
    public void FadeEnd(float seconds)
    {
        int count = (int)(seconds * Rate);
        for (int i = 0; i < count; i++) Data[Data.Length - 1 - i] *= (float)i / count;
    }

    // ==================== fichero ====================

    // WAV de 16 bits: una cabecera de 44 bytes y después las muestras, una detrás de otra
    // (en estéreo, izquierda y derecha alternadas).
    public static void SaveWav(string path, params SoundCanvas[] channels)
    {
        int samples = channels[0].Data.Length, rate = channels[0].Rate;
        int frame = channels.Length * 2; // bytes por instante de tiempo
        using (var w = new BinaryWriter(File.Create(path)))
        {
            w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + samples * frame);
            w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);                     // tamaño de este bloque
            w.Write((short)1);               // 1 = sin comprimir
            w.Write((short)channels.Length);
            w.Write(rate);
            w.Write(rate * frame);
            w.Write((short)frame);
            w.Write((short)16);              // bits por muestra
            w.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            w.Write(samples * frame);
            for (int i = 0; i < samples; i++)
                foreach (var c in channels)
                    w.Write((short)Mathf.RoundToInt(Mathf.Clamp(c.Data[i], -1f, 1f) * 32767f));
        }
    }
}
