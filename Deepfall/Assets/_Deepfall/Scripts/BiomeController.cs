using System;
using UnityEngine;

// Cambia el ambiente (niebla, luz, color del agua) según lo que ha avanzado el raíl.
// Así el nivel da la sensación de bajar, aunque el raíl vaya siempre recto.
public class BiomeController : MonoBehaviour
{
    [Serializable]
    public class Biome
    {
        public string title;
        [Tooltip("Z del raíl donde empieza")]
        public float startZ;
        [Tooltip("Color de la niebla y del fondo. Han de coincidir para que no se vea el corte")]
        public Color waterColor;
        public float fogDensity;
        public Color ambientColor;
        public Color lightColor;
        public float lightIntensity;
        [Tooltip("Faro de la nave: apagado cerca de la superficie, fuerte en el abismo")]
        public float headlightIntensity;
    }

    public Transform rail;
    public Camera cam;
    public Light sun;
    public Light headlight;
    public Biome[] biomes;

    [Tooltip("Unidades que dura la transición entre un bioma y el siguiente")]
    public float transitionLength = 90f;

    [Tooltip("El nombre del bioma sale un poco después de entrar, para no pisar el aviso de CHECKPOINT")]
    public float titleOffset = 30f;

    int titleShown = -1;

    void Start()
    {
        // Si empezamos en mitad del nivel (checkpoint), no repetimos títulos ya pasados.
        titleShown = CurrentIndex(rail.position.z - titleOffset - 1f);
        Apply(rail.position.z);
    }

    void Update()
    {
        float z = rail.position.z;
        Apply(z);

        int index = CurrentIndex(z - titleOffset);
        if (index > titleShown && GameManager.IsPlaying)
        {
            titleShown = index;
            GameManager.Instance.hud.ShowMessage(biomes[index].title, 3f);
        }
    }

    // Último bioma que ya ha empezado (-1 si ninguno)
    int CurrentIndex(float z)
    {
        int index = -1;
        for (int i = 0; i < biomes.Length; i++)
            if (z >= biomes[i].startZ) index = i;
        return index;
    }

    void Apply(float z)
    {
        int index = Mathf.Max(0, CurrentIndex(z));
        Biome to = biomes[index];
        Biome from = biomes[Mathf.Max(0, index - 1)];

        // t va de 0 (acabamos de entrar) a 1 (transición terminada). SmoothStep suaviza
        // el principio y el final para que el cambio no se note de golpe.
        float t = Mathf.SmoothStep(0f, 1f, (z - to.startZ) / transitionLength);

        Color water = Color.Lerp(from.waterColor, to.waterColor, t);
        RenderSettings.fogColor = water;
        cam.backgroundColor = water;
        RenderSettings.fogDensity = Mathf.Lerp(from.fogDensity, to.fogDensity, t);
        RenderSettings.ambientLight = Color.Lerp(from.ambientColor, to.ambientColor, t);
        sun.color = Color.Lerp(from.lightColor, to.lightColor, t);
        sun.intensity = Mathf.Lerp(from.lightIntensity, to.lightIntensity, t);
        headlight.intensity = Mathf.Lerp(from.headlightIntensity, to.headlightIntensity, t);
    }
}
