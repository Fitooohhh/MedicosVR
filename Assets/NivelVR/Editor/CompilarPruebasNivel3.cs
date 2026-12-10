using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;

// Compilaciones de prueba con listas de escenas explícitas.
public static class CompilarPruebasNivel3
{
    [MenuItem("Medicos VR/Nivel 3/Compilar APK para Quest")]
    public static void Quest()
    {
        Compilar(BuildTarget.Android, "Builds/PruebasNivel3/MedicosVR_Nivel3_Quest.apk");
    }

    [MenuItem("Medicos VR/Nivel 3/Compilar Windows para VM")]
    public static void Windows()
    {
        CompilarWindows("Builds/PruebasNivel3/Windows/MedicosVR_Nivel3.exe", false);
    }

    [MenuItem("Medicos VR/Niveles 2 y 3/Compilar Windows para VM")]
    public static void UrgenciasWindows()
    {
        CompilarWindows("Builds/PruebasNivel2y3/Windows/MedicosVR_Niveles2y3.exe", true);
    }

    [MenuItem("Medicos VR/Niveles 2 y 3/Compilar APK para Quest")]
    public static void UrgenciasQuest()
    {
        Compilar(BuildTarget.Android, "Builds/PruebasNivel2y3/MedicosVR_Niveles2y3_Quest.apk", true);
    }

    static void CompilarWindows(string destino, bool incluirUrgencias)
    {
        var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
        bool inicioXR = xr && xr.InitManagerOnStart;
        try
        {
            if (xr) xr.InitManagerOnStart = false;
            Compilar(BuildTarget.StandaloneWindows64, destino, incluirUrgencias);
        }
        finally
        {
            if (xr) xr.InitManagerOnStart = inicioXR;
        }
    }

    static void Compilar(BuildTarget plataforma, string destino, bool incluirUrgencias = false)
    {
        string salida = Path.GetFullPath(destino);
        Directory.CreateDirectory(Path.GetDirectoryName(salida));
        var escenas = new System.Collections.Generic.List<string>();
        if (incluirUrgencias) escenas.Add("Assets/NivelVR/Escenas/Nivel_2_Urgencias.unity");
        escenas.Add("Assets/NivelVR/Escenas/Nivel_3_Preparacion.unity");
        escenas.Add("Assets/NivelVR/Escenas/Nivel_4_Recuperacion.unity");
        var informe = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = escenas.ToArray(),
            locationPathName = salida,
            target = plataforma,
            options = BuildOptions.None
        });
        if (informe.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"La compilación {plataforma} terminó con {informe.summary.result}.");
        UnityEngine.Debug.Log($"[Medicos VR] {plataforma}: {salida}");
    }
}
