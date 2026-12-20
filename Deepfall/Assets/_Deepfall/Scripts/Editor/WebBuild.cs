using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Herramienta de EDITOR: menú "Deepfall → Compilar versión web".
// Genera la build Web en Builds/Web (carpeta ignorada por git), lista para subir a una web estática.
// También se puede lanzar sin abrir el editor:
//   Unity.exe -batchmode -quit -projectPath Deepfall -buildTarget WebGL -executeMethod WebBuild.Build
public static class WebBuild
{
    const string OutputPath = "Builds/Web";

    [MenuItem("Deepfall/Compilar versión web")]
    public static void Build()
    {
        // GitHub Pages e itch.io no siempre envían los ficheros comprimidos con la cabecera
        // Content-Encoding. Con la "decompression fallback" el propio cargador los descomprime,
        // así que la build funciona en cualquier servidor estático.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        // Plantilla propia (Assets/WebGLTemplates/Deepfall): pantalla completa, carga con la
        // tipografía del juego y aviso de girar el móvil.
        PlayerSettings.WebGL.template = "PROJECT:Deepfall";

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = OutputPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        });

        BuildSummary summary = report.summary;
        Debug.Log($"[WebBuild] {summary.result}: {summary.totalSize / (1024f * 1024f):0.0} MB, " +
                  $"{summary.totalErrors} errores, en {summary.totalTime}");

        // En modo batch, un código de salida distinto de 0 indica que la build ha fallado
        if (Application.isBatchMode && summary.result != BuildResult.Succeeded)
            EditorApplication.Exit(1);
    }
}
