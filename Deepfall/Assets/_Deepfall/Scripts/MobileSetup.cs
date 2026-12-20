using UnityEngine;

// Ajustes para jugar en el navegador de un móvil.
public static class MobileSetup
{
    // BeforeSceneLoad: antes de cargar la primera escena, así ya se dibuja con estos ajustes.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Apply()
    {
        if (!Application.isMobilePlatform) return;

        // Perfil de calidad "Mobile" (Edit → Project Settings → Quality): sin oclusión ambiental,
        // sombras más simples y se dibuja al 80 % de la resolución. La GPU de un móvil lo agradece.
        int mobile = System.Array.IndexOf(QualitySettings.names, "Mobile");
        if (mobile >= 0) QualitySettings.SetQualityLevel(mobile, true);
    }
}
