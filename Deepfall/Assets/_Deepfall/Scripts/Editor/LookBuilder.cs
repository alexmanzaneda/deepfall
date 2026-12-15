using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Herramienta de EDITOR: menú "Deepfall → Montar aspecto visual".
// Da brillo a los materiales luminosos y añade el postprocesado (retoques a la imagen ya
// dibujada, como los filtros de una foto) a las tres escenas.
public static class LookBuilder
{
    const string Root = "Assets/_Deepfall";
    const string ProfilePath = Root + "/Settings/DeepfallLook.asset";

    // El bloom hace brillar lo que pasa de 1 (el blanco máximo de la pantalla). Por eso estos
    // materiales usan un color "más fuerte que el blanco": el número es su canal más alto.
    static readonly (string material, float strength)[] Glowing =
    {
        ("Laser", 1.6f), ("Bomb_Glow", 1.5f), ("Ship_Glow", 1.6f),
        ("EnemyBullet", 1.7f), ("Enemy_DrifterGlow", 1.35f), ("Enemy_ChargerGlow", 1.6f), ("Enemy_TurretEye", 1.6f),
        ("Item_LaserGlow", 1.4f), ("Item_Shield", 1.4f), ("Item_BombBand", 1.4f),
        ("Obstacle_Lava", 1.3f), ("Obstacle_LavaCore", 1.6f), ("Obstacle_LavaCrown", 1.5f),
        ("FX_Impact", 1.6f), ("FX_EnemyDeath", 1.4f), ("FX_ChargerDeath", 1.4f), ("FX_TurretDeath", 1.4f), ("FX_TurretShot", 1.5f),
        ("FX_ShipExplosion", 1.7f), ("FX_ShipHit", 1.7f), ("FX_BombSparks", 1.6f), ("FX_VentEmbers", 1.7f), ("FX_Checkpoint", 1.6f),
        ("FX_ItemShield", 1.4f), ("FX_ItemLaser", 1.4f), ("FX_ItemBomb", 1.4f),
    };

    // Estos, además de brillar, reciben luz: así se les ven las caras talladas.
    static readonly (string material, float emission)[] LitAndGlowing =
    {
        ("Crystal_Cyan", 0.85f), ("Crystal_Magenta", 1.1f), ("Crystal_Green", 0.8f), ("Ship_Cockpit", 0.8f),
    };

    [MenuItem("Deepfall/Montar aspecto visual")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        foreach (var (name, strength) in Glowing) MakeGlow(name, strength);
        foreach (var (name, emission) in LitAndGlowing) MakeLitGlow(name, emission);
        BuildProfile();

        foreach (string name in new[] { SceneNames.Menu, SceneNames.Level, SceneNames.Credits })
        {
            var scene = EditorSceneManager.OpenScene(GameBaseBuilder.ScenePath(name), OpenSceneMode.Single);
            // Abrir una escena puede descargar assets: el perfil se carga después, no antes.
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);

            var look = GameObject.Find("Look");
            if (look == null) look = new GameObject("Look");
            var volume = GameBaseBuilder.GetOrAdd<Volume>(look);
            volume.isGlobal = true; // afecta a toda la escena, esté donde esté la cámara
            volume.sharedProfile = profile;

            var cam = Object.FindAnyObjectByType<Camera>();
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Deepfall: aspecto visual montado.");
    }

    static void BuildProfile()
    {
        GameBaseBuilder.EnsureFolder(Root, "Settings");
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
        }

        // Halo alrededor de lo que brilla
        var bloom = Effect<Bloom>(profile);
        bloom.threshold.Override(1f);
        bloom.intensity.Override(0.8f);
        bloom.scatter.Override(0.62f);

        // Comprime los colores de más de 1 para que no se quemen de golpe
        Effect<Tonemapping>(profile).mode.Override(TonemappingMode.Neutral);

        var color = Effect<ColorAdjustments>(profile);
        color.postExposure.Override(0.35f);
        color.contrast.Override(6f);
        color.saturation.Override(14f);

        // Esquinas algo más oscuras: lleva la vista al centro y da sensación de escotilla
        var vignette = Effect<Vignette>(profile);
        vignette.color.Override(new Color(0f, 0.03f, 0.08f));
        vignette.intensity.Override(0.22f);
        vignette.smoothness.Override(0.45f);

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssetIfDirty(profile);
    }

    static T Effect<T>(VolumeProfile profile) where T : VolumeComponent
    {
        if (profile.TryGet(out T effect)) return effect;
        effect = profile.Add<T>();
        // Cada efecto se guarda dentro del fichero del perfil; sin esto se perdería al cerrar Unity.
        AssetDatabase.AddObjectToAsset(effect, profile);
        return effect;
    }

    // Se puede repetir: lleva el canal más alto a 'strength', no multiplica lo que ya había.
    static void MakeGlow(string name, float strength)
    {
        if (!TryLoad(name, out var mat)) return;
        Color color = mat.GetColor("_BaseColor");
        float alpha = color.a;
        color *= strength / color.maxColorComponent;
        color.a = alpha;
        mat.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(mat);
    }

    static void MakeLitGlow(string name, float emission)
    {
        if (!TryLoad(name, out var mat)) return;
        Color color = mat.GetColor("_BaseColor");
        mat.shader = Shader.Find("Universal Render Pipeline/Lit");
        mat.SetFloat("_Smoothness", 0.3f);
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; // con None, URP vuelve a apagar la emisión
        mat.SetColor("_EmissionColor", color.linear * emission);
        EditorUtility.SetDirty(mat);
    }

    static bool TryLoad(string name, out Material mat)
    {
        mat = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + name + ".mat");
        if (mat == null) Debug.LogWarning("Deepfall: falta el material " + name);
        return mat != null;
    }
}
