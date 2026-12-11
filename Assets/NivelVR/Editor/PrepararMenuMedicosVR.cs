using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PrepararMenuMedicosVR
{
    public static void Ejecutar()
    {
        const string ruta = "Assets/NivelVR/Escenas/Menu_VR_Profesional.unity";
        var escena = EditorSceneManager.OpenScene(ruta, OpenSceneMode.Single);
        var raiz = GameObject.Find("MenuEscenaVR");
        if (!raiz) throw new System.Exception("Falta MenuEscenaVR.");
        GameObjectUtility.RemoveMonoBehavioursWithMissingScript(raiz);
        if (!raiz.GetComponent<MenuProfesionalVR>()) raiz.AddComponent<MenuProfesionalVR>();
        var escenas = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        escenas.RemoveAll(s => s.path == ruta);
        escenas.Insert(0, new EditorBuildSettingsScene(ruta, true));
        EditorBuildSettings.scenes = escenas.ToArray();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        AssetDatabase.SaveAssets();
        Debug.Log("Menú VR configurado como escena inicial.");
    }
}
