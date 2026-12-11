using UnityEngine;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
using System.IO;
using System.Collections.Generic;

// Perfil de compilación Android para Quest y activación del proveedor XR
public static class ConfigurarQuest
{
    const string Ruta="Assets/NivelVR/ConfiguracionXR";
    public static void Configurar()
    {
        CrearCarpetas();
        var contenedor=AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(Ruta+"/XRGeneralSettingsPerBuildTarget.asset");
        if(!contenedor){contenedor=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();AssetDatabase.CreateAsset(contenedor,Ruta+"/XRGeneralSettingsPerBuildTarget.asset");}
        var ajustes=contenedor.SettingsForBuildTarget(BuildTargetGroup.Android);
        if(!ajustes){ajustes=ScriptableObject.CreateInstance<XRGeneralSettings>();ajustes.name="Android Quest";ajustes.InitManagerOnStart=true;AssetDatabase.AddObjectToAsset(ajustes,contenedor);contenedor.SetSettingsForBuildTarget(BuildTargetGroup.Android,ajustes);}
        var manager=ajustes.Manager;
        if(!manager){manager=ScriptableObject.CreateInstance<XRManagerSettings>();manager.name="Proveedor Quest";ajustes.Manager=manager;AssetDatabase.AddObjectToAsset(manager,contenedor);}
        manager.automaticLoading=true;manager.automaticRunning=true;
        bool tiene=false;foreach(var loader in manager.activeLoaders)if(loader is OpenXRLoader)tiene=true;
        if(!tiene){var openXR=ScriptableObject.CreateInstance<OpenXRLoader>();openXR.name="OpenXR para Meta Quest";AssetDatabase.AddObjectToAsset(openXR,contenedor);manager.TryAddLoader(openXR);}
        EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,contenedor,true);
        // Activa el soporte de Meta Quest dentro de OpenXR. Sin esta función el APK
        // no arranca en el visor aunque OpenXR esté configurado.
        var openXRAjustes=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
        if(openXRAjustes){var metaQuest=openXRAjustes.GetFeature<MetaQuestFeature>();if(metaQuest&&!metaQuest.enabled){metaQuest.enabled=true;EditorUtility.SetDirty(openXRAjustes);}}
        EditorUtility.SetDirty(contenedor);EditorUtility.SetDirty(ajustes);EditorUtility.SetDirty(manager);

        PlayerSettings.productName="Proyecto Medicos";
        PlayerSettings.companyName="ProyectoMedicos";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android,"com.proyectomedicos.quirofano");
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel32;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel34;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.useCustomKeystore=false;
        // Vulkan primero y OpenGLES3 como respaldo. Ambos son compatibles con Quest 3.
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{UnityEngine.Rendering.GraphicsDeviceType.Vulkan,UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3});
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android,ManagedStrippingLevel.Medium);
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.runInBackground=true;
        var escenasDelJuego=new List<EditorBuildSettingsScene>();
        foreach(var guid in AssetDatabase.FindAssets("t:Scene",new[]{"Assets/NivelVR/Escenas"}))
        {
            string ruta=AssetDatabase.GUIDToAssetPath(guid);
            escenasDelJuego.Add(new EditorBuildSettingsScene(ruta,true));
        }
        escenasDelJuego.Sort((a,b)=>string.Compare(a.path,b.path,System.StringComparison.Ordinal));
        EditorBuildSettings.scenes=escenasDelJuego.ToArray();
        AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        Debug.Log("Android listo para Meta Quest: ARM64, IL2CPP, XR automático y niveles disponibles en Build Settings.");
    }
    public static void CrearAPK(){Configurar();string salida=Path.GetFullPath("Build/Practica_Quirofano_Quest.apk");Directory.CreateDirectory(Path.GetDirectoryName(salida));var opciones=new BuildPlayerOptions{scenes=System.Array.ConvertAll(EditorBuildSettings.scenes,e=>e.path),locationPathName=salida,target=BuildTarget.Android,options=BuildOptions.None};var resultado=BuildPipeline.BuildPlayer(opciones);if(resultado.summary.result!=BuildResult.Succeeded)throw new System.Exception("No se pudo generar el APK: "+resultado.summary.result);Debug.Log("APK creado: "+salida);}
    public static void CrearAPKNivel4(){Configurar();string salida=Path.GetFullPath("Build/Nivel4_Recuperacion_Quest.apk");Directory.CreateDirectory(Path.GetDirectoryName(salida));var opciones=new BuildPlayerOptions{scenes=new[]{"Assets/NivelVR/Escenas/Nivel_4_Recuperacion.unity"},locationPathName=salida,target=BuildTarget.Android,options=BuildOptions.None};var resultado=BuildPipeline.BuildPlayer(opciones);if(resultado.summary.result!=BuildResult.Succeeded)throw new System.Exception("No se pudo generar el APK del nivel 4: "+resultado.summary.result);Debug.Log("APK nivel 4 creado: "+salida);}
    public static void CrearAPKMenu(){Configurar();string salida=Path.GetFullPath("Build/Menu_MedicosVR_Quest.apk");Directory.CreateDirectory(Path.GetDirectoryName(salida));var opciones=new BuildPlayerOptions{scenes=System.Array.ConvertAll(EditorBuildSettings.scenes,e=>e.path),locationPathName=salida,target=BuildTarget.Android,options=BuildOptions.None};var resultado=BuildPipeline.BuildPlayer(opciones);if(resultado.summary.result!=BuildResult.Succeeded)throw new System.Exception("No se pudo generar el APK del menú: "+resultado.summary.result);Debug.Log("APK menú creado: "+salida);}
    static void CrearCarpetas(){if(!AssetDatabase.IsValidFolder("Assets/NivelVR"))AssetDatabase.CreateFolder("Assets","NivelVR");if(!AssetDatabase.IsValidFolder(Ruta))AssetDatabase.CreateFolder("Assets/NivelVR","ConfiguracionXR");}
}

public class CrearNivelAlAbrir
{
    public static void CrearEscena(){CrearNivelInicial.Crear();ConfigurarQuest.Configurar();}
    public static void CrearCincoNiveles(){CrearNivelInicial.Crear();CrearNivelesDosACinco.CrearTodo();ConfigurarQuest.Configurar();}
}
