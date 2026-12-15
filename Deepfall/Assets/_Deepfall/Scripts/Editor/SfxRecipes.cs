using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Herramienta de EDITOR: menú "Deepfall → Generar sonidos".
// Sintetiza todos los efectos y la música y los guarda en Assets/_Deepfall/Audio.
// Solo hace falta ejecutarlo si se cambia una receta: los WAV ya están en el repositorio.
//
// Cada receta suma capas en un SoundCanvas. El nombre del fichero es el del campo de SoundBank.
public static class SfxRecipes
{
    public const string Folder = "Assets/_Deepfall/Audio";
    const int Rate = 44100;

    [MenuItem("Deepfall/Generar sonidos")]
    public static void GenerateAll()
    {
        GameBaseBuilder.EnsureFolder("Assets/_Deepfall", "Audio");
        Ship();
        Enemies();
        Items();
        Boss();
        Interface();
        MusicRecipes.Generate();
        AssetDatabase.Refresh();

        foreach (string file in Directory.GetFiles(Folder, "*.wav")) SetImport(file.Replace('\\', '/'));
        Debug.Log("Deepfall: sonidos generados en " + Folder);
    }

    // recipe dibuja el sonido; después se quitan agudos, se ajusta el volumen y se guarda.
    static void Make(string name, float seconds, float peak, float lowPass, Action<SoundCanvas> recipe)
    {
        var canvas = new SoundCanvas((int)(seconds * Rate), Rate, Seed(name));
        recipe(canvas);
        canvas.LowPass(lowPass);
        canvas.FadeEnd(Mathf.Min(0.03f, seconds * 0.2f));
        SoundCanvas.Normalize(peak, canvas);
        SoundCanvas.SaveWav(Folder + "/" + name + ".wav", canvas);
    }

    // No usamos GetHashCode: no garantiza el mismo número en todas las versiones.
    static int Seed(string name)
    {
        int seed = 17;
        foreach (char c in name) seed = unchecked(seed * 31 + c);
        return seed & 0x7fffffff;
    }

    // Efectos cortos: sin comprimir (arrancan al instante). Música: comprimida y leída del disco
    // a trozos, porque un minuto de audio ocupa demasiada memoria.
    static void SetImport(string path)
    {
        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        bool music = Path.GetFileName(path).StartsWith("music");
        var settings = importer.defaultSampleSettings;
        settings.loadType = music ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
        settings.compressionFormat = music ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.PCM;
        settings.quality = 0.7f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    // ==================== nave ====================

    static void Ship()
    {
        // Se oye seis veces por segundo: corto, flojo y sin agudos que cansen
        Make("laser", 0.2f, 0.35f, 5000f, c =>
        {
            c.Tone(SoundCanvas.Sine, 0f, 0.17f, 1300f, 240f, 0.8f, 0.002f, 2.5f, 0.5f, 0.35f);
            c.Tone(SoundCanvas.Square, 0f, 0.09f, 650f, 180f, 0.2f, 0.002f, 3f);
        });
        Make("impact", 0.18f, 0.4f, 4500f, c =>
        {
            c.Noise(0f, 0.09f, 4000f, 600f, 0.7f, 0.001f, 3f);
            c.Tone(SoundCanvas.Sine, 0f, 0.15f, 420f, 130f, 0.8f, 0.001f, 3f);
        });
        // Golpe grave + casco metálico. Las frecuencias del metal no son múltiplos entre sí:
        // por eso suena a chapa y no a nota musical.
        Make("shipHurt", 0.6f, 0.75f, 4000f, c =>
        {
            c.Tone(SoundCanvas.Sine, 0f, 0.3f, 170f, 45f, 1f, 0.002f, 2f);
            c.Noise(0f, 0.2f, 2500f, 300f, 0.5f, 0.001f, 2.5f);
            foreach (float f in new[] { 311f, 497f, 823f, 1187f })
                c.Tone(SoundCanvas.Sine, 0f, 0.55f, f, f * 0.97f, 0.16f, 0.002f, 3f);
            c.Drive(1.4f);
        });
        Make("shipExplosion", 2f, 0.85f, 3500f, c =>
        {
            c.Noise(0f, 1.5f, 3500f, 90f, 1f, 0.002f, 2f);
            c.Tone(SoundCanvas.Sine, 0f, 1.1f, 110f, 26f, 1.1f, 0.003f, 1.6f);
            c.Noise(0.28f, 0.7f, 900f, 70f, 0.7f, 0.01f, 2f); // segunda explosión, más apagada
            c.Drive(1.8f);
            c.Bubbles(0.5f, 1.2f, 22, 250f, 900f, 0.14f);
        });
        Make("bombLaunch", 0.5f, 0.55f, 4000f, c =>
        {
            c.Tone(SoundCanvas.Sine, 0f, 0.22f, 260f, 80f, 1f, 0.002f, 2f);
            c.Noise(0.02f, 0.42f, 500f, 2200f, 0.35f, 0.08f, 1.5f, 250f);
            c.Bubbles(0.05f, 0.3f, 7, 400f, 1000f, 0.2f);
        });
        // La más fuerte del juego: golpe seco, subgrave que cae, rumor largo y burbujas
        Make("bombExplosion", 2.4f, 0.9f, 4000f, c =>
        {
            c.Noise(0f, 0.12f, 6000f, 1500f, 0.8f, 0.001f, 2f);
            c.Noise(0f, 1.9f, 2200f, 60f, 1.1f, 0.004f, 1.8f);
            c.Tone(SoundCanvas.Sine, 0f, 1.5f, 130f, 24f, 1.4f, 0.003f, 1.5f);
            c.Drive(2.2f);
            c.Echo(0.19f, 0.35f, 0.5f);
            c.Bubbles(0.4f, 1.7f, 30, 180f, 800f, 0.12f);
        });
        Make("bombEmpty", 0.28f, 0.4f, 3000f, c =>
        {
            c.Tone(SoundCanvas.Square, 0f, 0.1f, 196f, 190f, 0.5f, 0.003f, 1f);
            c.Tone(SoundCanvas.Square, 0.13f, 0.14f, 147f, 140f, 0.5f, 0.003f, 1f);
        });
        // Remolino: el ruido sube y vuelve a bajar, como el agua al pasar las aletas
        Make("barrelRoll", 0.7f, 0.55f, 5000f, c =>
        {
            c.Noise(0f, 0.36f, 300f, 2400f, 0.5f, 0.2f, 0.7f, 150f);
            c.Noise(0.22f, 0.45f, 2400f, 250f, 0.6f, 0.12f, 1.5f, 150f);
            c.Tone(SoundCanvas.Sine, 0f, 0.5f, 140f, 330f, 0.25f, 0.15f, 1f);
            c.Bubbles(0.1f, 0.45f, 14, 500f, 1400f, 0.2f);
        });
    }

    // ==================== enemigos y obstáculos ====================

    static void Enemies()
    {
        Make("enemyHurt", 0.25f, 0.45f, 3500f, c =>
            c.Tone(SoundCanvas.Saw, 0f, 0.22f, 480f, 260f, 0.7f, 0.004f, 1.8f, 0.27f, 0.3f, 38f, 0.5f));
        Make("enemyDeath", 0.9f, 0.6f, 3500f, c =>
        {
            c.Tone(SoundCanvas.Saw, 0f, 0.5f, 520f, 70f, 0.6f, 0.004f, 1.5f, 0.31f, 0.35f, 24f, 0.5f);
            c.Noise(0f, 0.4f, 2600f, 200f, 0.6f, 0.002f, 2f);
            c.Bubbles(0.15f, 0.6f, 14, 300f, 1100f, 0.3f);
        });
        // "Blup" que sube: se distingue del láser propio, que baja
        Make("enemyShoot", 0.32f, 0.45f, 3000f, c =>
        {
            c.Tone(SoundCanvas.Sine, 0f, 0.28f, 170f, 620f, 0.9f, 0.015f, 1.6f, 0.5f, 0.4f);
            c.Noise(0f, 0.12f, 1200f, 400f, 0.25f, 0.005f, 2f);
        });
        // Embestida: gruñido que sube de tono y de ritmo, aviso de que viene hacia ti
        Make("enemyRam", 0.95f, 0.6f, 2800f, c =>
        {
            c.Tone(SoundCanvas.Saw, 0f, 0.9f, 75f, 290f, 0.8f, 0.25f, 0.6f, 0.5f, 0.25f, 27f, 0.7f);
            c.Noise(0.1f, 0.8f, 300f, 1600f, 0.3f, 0.4f, 0.8f, 120f);
            c.Drive(1.5f);
        });
        // Se lanza: bocado rápido que pasa de largo
        Make("enemyCharge", 0.6f, 0.6f, 3200f, c =>
        {
            Growl(c, 0f, 0.5f, 260f, 90f, 0.6f, 0.02f, 1.4f);
            c.Noise(0f, 0.55f, 2600f, 300f, 0.5f, 0.06f, 1.5f, 150f);
        });
        Make("obstacle", 0.7f, 0.65f, 3000f, c =>
        {
            c.Tone(SoundCanvas.Sine, 0f, 0.3f, 130f, 48f, 1f, 0.002f, 2f);
            c.Noise(0f, 0.15f, 1800f, 300f, 0.7f, 0.001f, 2f);
            for (int i = 0; i < 6; i++) // piedras que se desprenden
                c.Noise(0.08f + i * 0.07f, 0.09f, c.Random(700f, 1800f), 250f, 0.35f - i * 0.045f, 0.001f, 3f);
        });
        // Chorro de fumarola: presión que sale de golpe y se sostiene, con borboteo
        Make("ventEruption", 1.3f, 0.6f, 3000f, c =>
        {
            c.Noise(0f, 1.25f, 1600f, 500f, 0.7f, 0.05f, 1.1f, 100f);
            c.Tone(SoundCanvas.Sine, 0f, 0.6f, 95f, 40f, 0.8f, 0.01f, 1.5f);
            c.Bubbles(0.05f, 1f, 24, 200f, 700f, 0.22f);
        });
    }

    // ==================== ítems: todos suben de tono (algo bueno), cada uno con su timbre ====================

    static void Items()
    {
        // Supply Ring: campana limpia
        Make("pickupShield", 0.9f, 0.5f, 6000f, c =>
        {
            Bell(c, 0f, 0.5f, Note(69), 0.6f);
            Bell(c, 0.09f, 0.75f, Note(76), 0.6f);
            c.Tone(SoundCanvas.Sine, 0f, 0.4f, 220f, 660f, 0.25f, 0.05f, 1.5f);
            c.Echo(0.13f, 0.35f, 0.5f);
        });
        // Mejora del láser: arpegio eléctrico rápido
        Make("pickupLaser", 0.8f, 0.45f, 5000f, c =>
        {
            int[] notes = { 62, 67, 69, 74, 81 };
            for (int i = 0; i < notes.Length; i++)
                c.Tone(SoundCanvas.Square, i * 0.065f, 0.2f, Note(notes[i]), Note(notes[i]), 0.4f, 0.003f, 2f);
            c.Echo(0.11f, 0.4f, 0.5f);
        });
        // Tercer ítem (bombas): grave y con cuerpo
        Make("pickupBomb", 0.8f, 0.55f, 4000f, c =>
        {
            c.Tone(SoundCanvas.Saw, 0f, 0.2f, Note(45), Note(45), 0.5f, 0.004f, 1.5f);
            c.Tone(SoundCanvas.Saw, 0.14f, 0.45f, Note(52), Note(52), 0.5f, 0.004f, 2f);
            Bell(c, 0.14f, 0.5f, Note(64), 0.3f);
            c.Bubbles(0.2f, 0.4f, 6, 400f, 900f, 0.2f);
        });
    }

    // ==================== boss ====================

    static void Boss()
    {
        // Alarma: dos notas muy juntas (un semitono) chocan entre sí y crean tensión
        Make("bossWarning", 2.4f, 0.65f, 3000f, c =>
        {
            for (int i = 0; i < 3; i++)
            {
                float t = i * 0.72f;
                c.Tone(SoundCanvas.Square, t, 0.34f, Note(57), Note(57), 0.4f, 0.01f, 0.6f);
                c.Tone(SoundCanvas.Square, t + 0.3f, 0.4f, Note(56), Note(56), 0.4f, 0.01f, 0.8f);
                c.Tone(SoundCanvas.Sine, t, 0.65f, 70f, 45f, 0.8f, 0.01f, 1.2f);
            }
            c.Echo(0.21f, 0.35f, 0.45f);
        });
        Make("bossRoar", 2.4f, 0.8f, 2200f, c =>
        {
            Growl(c, 0f, 0.7f, 62f, 125f, 0.8f, 0.2f, 0.25f);
            Growl(c, 0.55f, 1.6f, 125f, 48f, 1f, 0.12f, 1.1f);
            c.Noise(0.1f, 1.9f, 1100f, 250f, 0.4f, 0.35f, 1.2f, 100f);
            c.Drive(1.8f);
            c.Echo(0.17f, 0.4f, 0.45f);
        });
        Make("bossAttack", 0.75f, 0.65f, 3000f, c =>
        {
            Growl(c, 0f, 0.6f, 210f, 80f, 0.8f, 0.03f, 1.5f);
            c.Noise(0f, 0.35f, 2500f, 350f, 0.5f, 0.01f, 2f);
            c.Drive(1.5f);
        });
        // Coraza: golpe sordo de metal, sin brillo. Dice "aquí no haces daño"
        Make("bossArmor", 0.25f, 0.4f, 3000f, c =>
        {
            foreach (float f in new[] { 233f, 389f, 641f })
                c.Tone(SoundCanvas.Sine, 0f, 0.22f, f, f * 0.98f, 0.35f, 0.001f, 4f);
            c.Noise(0f, 0.05f, 2000f, 500f, 0.4f, 0.001f, 3f);
        });
        // Cambio de fase: sube, estalla y ruge más agudo que el rugido normal
        Make("bossPhase", 2.6f, 0.8f, 2800f, c =>
        {
            c.Tone(SoundCanvas.Saw, 0f, 0.9f, 80f, 420f, 0.4f, 0.5f, 0.3f, 1.5f, 0.2f);
            c.Noise(0f, 0.9f, 300f, 2500f, 0.3f, 0.6f, 0.3f, 150f);
            c.Tone(SoundCanvas.Sine, 0.85f, 0.9f, 120f, 30f, 1.2f, 0.003f, 1.8f);
            Growl(c, 0.85f, 1.5f, 190f, 70f, 1f, 0.05f, 1.1f);
            c.Drive(1.7f);
            c.Echo(0.17f, 0.35f, 0.4f);
        });
        Make("bossDeath", 3.6f, 0.85f, 3000f, c =>
        {
            Growl(c, 0f, 2.2f, 170f, 28f, 1f, 0.05f, 0.9f);
            for (int i = 0; i < 4; i++) // explosiones cada vez más seguidas, y la grande al final
            {
                float t = 0.35f + 1.2f * Mathf.Sqrt(i / 3f);
                float size = i == 3 ? 1.3f : 0.6f;
                c.Noise(t, 0.6f + size, 2400f, 70f, size * 0.8f, 0.002f, 2f);
                c.Tone(SoundCanvas.Sine, t, 0.5f + size * 0.7f, 120f, 25f, size, 0.003f, 1.8f);
            }
            c.Drive(1.7f);
            c.Echo(0.23f, 0.4f, 0.4f);
            c.Bubbles(1.6f, 1.6f, 35, 150f, 800f, 0.14f);
        });
    }

    // Voz de criatura: tres sierras casi iguales (se "pelean" entre ellas) que tiemblan a ritmos distintos.
    static void Growl(SoundCanvas c, float start, float duration, float from, float to, float gain, float attack, float curve)
    {
        c.Tone(SoundCanvas.Saw, start, duration, from, to, gain * 0.5f, attack, curve, 0.5f, 0.2f, 23f, 0.7f);
        c.Tone(SoundCanvas.Saw, start, duration, from * 1.03f, to * 0.96f, gain * 0.4f, attack, curve, 0.25f, 0.3f, 17f, 0.6f);
        c.Tone(SoundCanvas.Saw, start, duration, from * 1.52f, to * 1.47f, gain * 0.25f, attack, curve, 1.4f, 0.25f, 31f, 0.8f);
    }

    // ==================== partida e interfaz ====================

    static void Interface()
    {
        // Sonar: una nota clara y su quinta, con eco
        Make("checkpoint", 1.5f, 0.5f, 5000f, c =>
        {
            Bell(c, 0f, 0.7f, Note(74), 0.5f);
            Bell(c, 0.16f, 1.1f, Note(81), 0.6f);
            c.Echo(0.24f, 0.45f, 0.6f);
        });
        // Desciende por un acorde menor y se hunde
        Make("gameOver", 3.4f, 0.6f, 2500f, c =>
        {
            int[] notes = { 62, 58, 55, 50 };
            for (int i = 0; i < notes.Length; i++)
            {
                float length = i == 3 ? 1.9f : 0.8f;
                c.Tone(SoundCanvas.Saw, i * 0.42f, length, Note(notes[i]), Note(notes[i]) * 0.985f, 0.35f, 0.03f, 1.4f);
                c.Tone(SoundCanvas.Saw, i * 0.42f, length, Note(notes[i]) * 1.006f, Note(notes[i]) * 0.98f, 0.3f, 0.03f, 1.4f);
            }
            c.Tone(SoundCanvas.Sine, 1.26f, 2f, 75f, 34f, 0.8f, 0.02f, 1.3f);
            c.Echo(0.31f, 0.4f, 0.5f);
        });
        // El primer medio segundo está vacío: deja oír antes la explosión del boss
        Make("victory", 4f, 0.6f, 4500f, c =>
        {
            int[] notes = { 57, 62, 66, 69, 74, 78 };
            for (int i = 0; i < notes.Length; i++)
            {
                Bell(c, 0.5f + i * 0.17f, 1.6f, Note(notes[i]), 0.4f);
                c.Tone(SoundCanvas.Saw, 0.5f + i * 0.17f, 0.35f, Note(notes[i] - 12), Note(notes[i] - 12), 0.25f, 0.01f, 1.5f);
            }
            foreach (int n in new[] { 50, 57, 62, 66 })
                c.Tone(SoundCanvas.Saw, 1.52f, 2.3f, Note(n), Note(n), 0.2f, 0.1f, 1.2f);
            c.Echo(0.26f, 0.4f, 0.5f);
        });
        Make("uiClick", 0.12f, 0.4f, 4000f, c =>
            c.Tone(SoundCanvas.Sine, 0f, 0.1f, 420f, 880f, 0.8f, 0.004f, 2f));
        Make("uiHover", 0.07f, 0.22f, 4000f, c =>
            c.Tone(SoundCanvas.Sine, 0f, 0.06f, 620f, 700f, 0.8f, 0.006f, 1.5f));
    }

    // Campana: el tono principal y dos parciales más agudos que se apagan antes.
    static void Bell(SoundCanvas c, float start, float duration, float frequency, float gain)
    {
        c.Tone(SoundCanvas.Sine, start, duration, frequency, frequency, gain, 0.003f, 2.5f);
        c.Tone(SoundCanvas.Sine, start, duration * 0.6f, frequency * 2.01f, frequency * 2.01f, gain * 0.4f, 0.003f, 3f);
        c.Tone(SoundCanvas.Sine, start, duration * 0.3f, frequency * 3.9f, frequency * 3.9f, gain * 0.2f, 0.003f, 3f);
    }

    // Número de nota MIDI a frecuencia: 69 es el La de 440 Hz y cada 12 notas se dobla.
    public static float Note(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);
}
