using UnityEngine;

// Música del juego, compuesta por código: cada pista es una lista de notas y golpes sobre una
// rejilla de tiempos. La ejecuta SfxRecipes.GenerateAll (menú "Deepfall → Generar sonidos").
//
// Los tres temas comparten timbres (colchón, campana de sonar, bajo) para que suenen al mismo
// mundo; cambian el ritmo y la tensión: calma en el menú, avance en el nivel, peligro en el boss.
public static class MusicRecipes
{
    // 22.050 muestras por segundo llegan hasta 11 kHz. De sobra para un ambiente submarino,
    // que no tiene agudos, y el fichero ocupa la mitad.
    const int Rate = 22050;

    static SoundCanvas left, right;
    static float beat; // segundos que dura un tiempo

    public static void Generate()
    {
        Menu();
        Level();
        Boss();
        left = right = null; // que no se queden en memoria en el editor
    }

    static void Begin(float beatsPerMinute, int beats, int seed)
    {
        // Duración exacta en muestras: la pista acaba justo donde empezaría el tiempo siguiente.
        int samplesPerBeat = Mathf.RoundToInt(Rate * 60f / beatsPerMinute);
        beat = (float)samplesPerBeat / Rate;
        left = new SoundCanvas(samplesPerBeat * beats, Rate, seed, true);
        right = new SoundCanvas(samplesPerBeat * beats, Rate, seed + 1, true);
    }

    static void End(string name, float echoBeats, float echoMix, float lowPass, float peak)
    {
        // El eco de cada lado va a un ritmo distinto: da sensación de espacio grande.
        left.Echo(echoBeats * beat, 0.42f, echoMix);
        right.Echo(echoBeats * beat * 1.5f, 0.36f, echoMix);
        left.LowPass(lowPass);
        right.LowPass(lowPass);
        SoundCanvas.Normalize(peak, left, right);
        SoundCanvas.SaveWav(SfxRecipes.Folder + "/" + name + ".wav", left, right);
    }

    // ==================== temas ====================

    // Menú y créditos: 40 s, casi sin ritmo. Re menor.
    static void Menu()
    {
        Begin(60f, 40, 101);
        Water(0.16f, 420f, 3);

        int[][] chords =
        {
            new[] { 38, 57, 60, 64 }, // Re menor con novena
            new[] { 34, 53, 57, 62 }, // Si bemol
            new[] { 41, 55, 57, 60 }, // Fa
            new[] { 33, 52, 55, 59 }, // La menor con novena
        };
        for (int i = 0; i < chords.Length; i++)
        {
            float at = i * 10f;
            Sub(at, 11f, chords[i][0], 0.5f);
            for (int n = 1; n < 4; n++) Pad(at, 14f, chords[i][n], 0.24f, 3.5f);
        }

        // Campanas sueltas: { tiempo, nota }
        float[,] bells =
        {
            { 2, 81 }, { 3.5f, 76 }, { 7, 72 }, { 12, 77 }, { 13.5f, 74 }, { 18, 69 },
            { 22, 79 }, { 23.5f, 76 }, { 25, 72 }, { 31, 76 }, { 33.5f, 71 }, { 37, 67 },
        };
        for (int i = 0; i < bells.GetLength(0); i++)
            Bell(bells[i, 0], (int)bells[i, 1], 0.32f, i % 2 == 0 ? -0.5f : 0.5f);

        Bubbles(9f, 1.5f, 8);
        Bubbles(27f, 2f, 10);
        End("musicMenu", 0.75f, 0.55f, 3800f, 0.6f);
    }

    // Nivel: 24 compases (60 s). Mi menor. Cada 8 compases se añade una capa, para que no canse.
    static void Level()
    {
        const int bars = 24;
        Begin(96f, bars * 4, 202);
        Water(0.07f, 500f, 4);

        int[] roots = { 40, 40, 36, 38, 40, 43, 45, 47 };
        int[][] chords =
        {
            new[] { 64, 67, 71 }, new[] { 64, 66, 71 }, new[] { 64, 67, 72 }, new[] { 62, 66, 69 },
            new[] { 64, 67, 71 }, new[] { 62, 67, 71 }, new[] { 64, 69, 72 }, new[] { 63, 66, 71 },
        };
        // Medio compás = corchea. Grupos de 3+3+2: empuja hacia delante sin ser machacón.
        int[] bassPattern = { 1, 0, 0, 1, 0, 0, 1, 0 };
        int[] arpPattern = { 0, 1, 2, 1, 0, 2, 1, 2 };

        for (int bar = 0; bar < bars; bar++)
        {
            int section = bar / 8, step = bar % 8;
            float at = bar * 4f;
            bool rest = bar == bars - 1; // el último compás respira antes de volver a empezar

            foreach (int n in chords[step]) Pad(at, 5.5f, n - 12, 0.15f, 0.7f);

            for (int i = 0; i < 8; i++)
            {
                float t = at + i * 0.5f;
                if (bassPattern[i] == 1) Bass(t, roots[step], 0.34f);
                else if (section == 2 && !rest && i % 2 == 1) Bass(t, roots[step] + 12, 0.16f);

                if (section >= 1) Pluck(t, chords[step][arpPattern[i]], 0.24f, i % 2 == 0 ? -0.6f : 0.6f);
                if (section >= 1 && !rest && i % 2 == 1) Hat(t, 0.07f);
            }
            if (!rest)
            {
                Kick(at, 0.5f);
                Kick(at + 2.5f, 0.4f);
                Tom(at + 2f - (step == 7 ? 0.5f : 0f), 0.3f);
                if (step == 7) Tom(at + 3.5f, 0.35f);
            }
        }

        // Melodía de sonar: frases cortas con huecos, en las dos últimas partes
        float[,] lead =
        {
            { 34, 83 }, { 35.5f, 79 }, { 42, 78 }, { 43.5f, 76 }, { 50, 79 }, { 51.5f, 83 }, { 58, 81 }, { 59.5f, 78 },
            { 64, 76 }, { 65.5f, 79 }, { 67, 83 }, { 72, 84 }, { 73.5f, 79 }, { 75, 78 },
            { 80, 83 }, { 81.5f, 79 }, { 83, 74 }, { 88, 76 }, { 89.5f, 81 }, { 91, 78 },
        };
        for (int i = 0; i < lead.GetLength(0); i++)
            Bell(lead[i, 0], (int)lead[i, 1], 0.36f, i % 2 == 0 ? -0.3f : 0.3f);

        Bubbles(30f, 1.2f, 8);
        Bubbles(92f, 2f, 12);
        End("musicLevel", 0.75f, 0.4f, 5000f, 0.7f);
    }

    // Boss: 24 compases rápidos (42 s). Re frigio: la segunda nota está a un semitono de la
    // primera, el choque que más suena a amenaza.
    static void Boss()
    {
        const int bars = 24;
        Begin(138f, bars * 4, 303);

        int[] roots = { 38, 38, 39, 38, 38, 36, 39, 44 };
        int[] gallop = { 1, 0, 1, 1, 1, 0, 1, 1, 1, 0, 1, 1, 1, 1, 1, 1 }; // semicorcheas
        int[] tension = { 74, 75, 74, 70, 68, 70, 74, 75 };

        for (int bar = 0; bar < bars; bar++)
        {
            int section = bar / 8, step = bar % 8;
            float at = bar * 4f;

            for (int i = 0; i < 16; i++)
                if (gallop[i] == 1) Bass(at + i * 0.25f, roots[step], i % 4 == 0 ? 0.42f : 0.28f, 0.45f);

            for (int i = 0; i < 4; i++)
            {
                Kick(at + i, 0.6f);
                if (i % 2 == 1) Tom(at + i, 0.5f);
                Hat(at + i + 0.5f, 0.1f);
                if (section == 2) Hat(at + i + 0.25f, 0.06f);
            }
            if (step == 7) // redoble al final de cada parte
                for (int i = 0; i < 6; i++) Tom(at + 2.5f + i * 0.25f, 0.25f + i * 0.06f);

            // Acordes graves y cortos: tónica, tritono y octava
            if (step % 2 == 0)
                foreach (int n in new[] { 0, 6, 12 }) Pad(at, 2.2f, roots[step] + 12 + n, 0.24f, 0.04f);

            if (section >= 1)
                for (int i = 0; i < 8; i++)
                    Pluck(at + i * 0.5f, tension[i] + (roots[step] == 39 ? 1 : 0), 0.3f, i % 2 == 0 ? -0.5f : 0.5f);

            // Última parte: sirena lejana que sube y baja
            if (section == 2 && step % 2 == 1)
            {
                Both(SoundCanvas.Square, at, 2f, SfxRecipes.Note(62), SfxRecipes.Note(68), 0.1f, 0.2f, 0.5f);
                Both(SoundCanvas.Square, at + 2f, 2f, SfxRecipes.Note(68), SfxRecipes.Note(62), 0.1f, 0.05f, 1f);
            }
        }
        left.Drive(1.3f);
        right.Drive(1.3f);
        End("musicBoss", 0.75f, 0.25f, 5000f, 0.55f);
    }

    // ==================== instrumentos (el tiempo, en pulsos) ====================

    // La misma nota en los dos lados, un poco desafinada en uno: así suena ancha.
    static void Both(System.Func<float, float> wave, float at, float beats, float from, float to, float gain,
        float attack, float curve, float detune = 0.002f)
    {
        left.Tone(wave, at * beat, beats * beat, from * (1f - detune), to * (1f - detune), gain, attack, curve);
        right.Tone(wave, at * beat, beats * beat, from * (1f + detune), to * (1f + detune), gain, attack, curve);
    }

    // Colchón: sierras desafinadas que entran despacio
    static void Pad(float at, float beats, int note, float gain, float attack)
    {
        float f = SfxRecipes.Note(note);
        Both(SoundCanvas.Saw, at, beats, f, f, gain, attack, 1.2f, 0.003f);
        Both(SoundCanvas.Sine, at, beats, f * 1.004f, f * 1.004f, gain, attack, 1.2f, -0.002f);
    }

    static void Sub(float at, float beats, int note, float gain) =>
        Both(SoundCanvas.Sine, at, beats, SfxRecipes.Note(note), SfxRecipes.Note(note), gain, 1.5f, 1f, 0f);

    static void Bass(float at, int note, float gain, float beats = 0.9f)
    {
        float f = SfxRecipes.Note(note);
        // El grave va centrado, igual en los dos lados: es lo que mejor reproducen los altavoces
        Both(SoundCanvas.Saw, at, beats, f, f, gain * 0.6f, 0.005f, 2f, 0f);
        Both(SoundCanvas.Sine, at, beats, f, f, gain, 0.005f, 1.5f, 0f);
    }

    static void Bell(float at, int note, float gain, float pan)
    {
        float f = SfxRecipes.Note(note);
        Panned(SoundCanvas.Sine, at, 3f, f, gain, pan, 3f);
        Panned(SoundCanvas.Sine, at, 1.5f, f * 2.01f, gain * 0.35f, pan, 3f);
    }

    static void Pluck(float at, int note, float gain, float pan) =>
        Panned(SoundCanvas.Saw, at, 0.6f, SfxRecipes.Note(note), gain, pan, 3f);

    // pan: -1 = izquierda, 0 = centro, 1 = derecha
    static void Panned(System.Func<float, float> wave, float at, float beats, float f, float gain, float pan, float curve)
    {
        left.Tone(wave, at * beat, beats * beat, f, f, gain * (1f - pan) * 0.5f, 0.004f, curve);
        right.Tone(wave, at * beat, beats * beat, f, f, gain * (1f + pan) * 0.5f, 0.004f, curve);
    }

    static void Kick(float at, float gain) =>
        Both(SoundCanvas.Sine, at, 0.28f / beat, 120f, 42f, gain, 0.002f, 2f, 0f);

    static void Tom(float at, float gain)
    {
        Both(SoundCanvas.Sine, at, 0.22f / beat, 210f, 95f, gain, 0.002f, 2.5f, 0f);
        left.Noise(at * beat, 0.14f, 2600f, 700f, gain * 0.5f, 0.002f, 3f, 200f);
        right.Noise(at * beat, 0.14f, 2600f, 700f, gain * 0.5f, 0.002f, 3f, 200f);
    }

    static void Hat(float at, float gain)
    {
        left.Noise(at * beat, 0.05f, 8000f, 8000f, gain, 0.001f, 3f, 3000f);
        right.Noise(at * beat, 0.05f, 8000f, 8000f, gain, 0.001f, 3f, 3000f);
    }

    static void Bubbles(float at, float seconds, int count)
    {
        left.Bubbles(at * beat, seconds, count, 350f, 1100f, 0.07f);
        right.Bubbles(at * beat + 0.15f, seconds, count, 350f, 1100f, 0.07f);
    }

    // Fondo de agua: ruido muy grave cuyo volumen sube y baja despacio. 'waves' es el número
    // ENTERO de olas en la pista: si no fuera entero, el volumen saltaría al cerrar el bucle.
    static void Water(float gain, float cutoff, int waves)
    {
        foreach (var channel in new[] { left, right })
        {
            int length = channel.Data.Length;
            var noise = new SoundCanvas(length, Rate, channel == left ? 7 : 8, true);
            for (int i = 0; i < length; i++) noise.Data[i] = noise.Random(-1f, 1f);
            noise.LowPass(cutoff);
            noise.LowPass(cutoff);
            SoundCanvas.Normalize(1f, noise);
            for (int i = 0; i < length; i++)
                channel.Data[i] += noise.Data[i] * gain * (0.65f + 0.35f * SoundCanvas.Sine((float)i / length * waves));
        }
    }
}
