using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ConstruirMenuSala
{
    public static void Ejecutar()
    {
        const string menuPath="Assets/NivelVR/Escenas/Menu_Principal.unity";
        const string nivelPath="Assets/NivelVR/Escenas/Nivel_1_Quirofano.unity";
        var menu=EditorSceneManager.OpenScene(menuPath,OpenSceneMode.Single);
        var nivel=EditorSceneManager.OpenScene(nivelPath,OpenSceneMode.Additive);
        foreach(var root in nivel.GetRootGameObjects())
        {
            string n=root.name.ToLowerInvariant();
            if(n.Contains("jugador")||n.Contains("camara")||n.Contains("paciente")||n.Contains("cuerpo_del_paciente")||n.Contains("torso_del_paciente")||n.Contains("cabeza_del_paciente")) continue;
            var copia=Object.Instantiate(root);
            copia.name=root.name;
            SceneManager.MoveGameObjectToScene(copia,menu);
        }
        foreach(var root in menu.GetRootGameObjects()) LimpiarPaciente(root);
        EditorSceneManager.CloseScene(nivel,true);
        EditorSceneManager.MarkSceneDirty(menu);
        EditorSceneManager.SaveScene(menu);
        Debug.Log("Menu principal preparado con la sala del nivel 1 y camilla vacia.");
    }

    static void LimpiarPaciente(GameObject go)
    {
        for(int i=go.transform.childCount-1;i>=0;i--) LimpiarPaciente(go.transform.GetChild(i).gameObject);
        if(go.name=="MenuEscenaVR"||go.name=="Camara_Menu_VR"||go.name=="Interfaz_Menu_MedicosVR") return;
        string n=go.name.ToLowerInvariant();
        if(n.Contains("paciente")||n.Contains("torso_del")||n.Contains("cuerpo_del")||n.Contains("cabeza_del")||n.Contains("mano_")||n.Contains("brazo_")||n.Contains("asa_intestinal")||n.Contains("intestino")||n.Contains("higado")||n.Contains("estomago")||n.Contains("rinon")||n.Contains("cavidad_abdominal")||n.Contains("cubierta_abdominal")||n.Contains("campo_quirurgico")||n.Contains("panel_de_instrucciones")||n=="instrucciones") Object.DestroyImmediate(go);
    }
}
