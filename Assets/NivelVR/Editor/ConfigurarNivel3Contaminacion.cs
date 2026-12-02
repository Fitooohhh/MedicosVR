using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ConfigurarNivel3Contaminacion
{
    const string Escena = "Assets/NivelVR/Escenas/Nivel_3_Preparacion.unity";

    [MenuItem("Médicos VR/Configurar Nivel 3 - Contaminación")]
    public static void Aplicar()
    {
        var escena = EditorSceneManager.OpenScene(Escena, OpenSceneMode.Single);
        var anterior = Object.FindObjectOfType<NivelContaminacionVR>();
        if (!anterior) anterior = new GameObject("Control_contaminacion_Nivel_3").AddComponent<NivelContaminacionVR>();
        anterior.escenaSiguiente = "Nivel_4_Recuperacion";
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log("Nivel 3 configurado: control de contaminación con 10 fases.");
    }

    public static void AplicarBatch() { Aplicar(); EditorApplication.Exit(0); }
}
