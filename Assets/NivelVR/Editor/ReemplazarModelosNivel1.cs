using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Sustituye únicamente la apariencia visual del Nivel 1 y conserva sus scripts.
public static class ReemplazarModelosNivel1
{
    const string Escena = "Assets/NivelVR/Escenas/Nivel_1_Quirofano.unity";
    const string Raiz = "Modelos_companero_Nivel1";

    static readonly Dictionary<string, string> Modelos = new Dictionary<string, string>
    {
        { "Separador_Abdominal", "Assets/Modelos_Companero/Nivel 1/01 Separador abdominal.blend" },
        { "Pinza_de_Extraccion", "Assets/Modelos_Companero/Nivel 1/02 Pinza para coagulo.blend" },
        { "Gasa_esteril", "Assets/Modelos_Companero/Nivel 1/03 Gasa esteril.blend" },
        { "Higado", "Assets/Modelos_Companero/Nivel 1/05 Higado.blend" },
        { "Estomago", "Assets/Modelos_Companero/Nivel 1/06 Estomago.blend" },
        { "Intestino_delgado", "Assets/Modelos_Companero/Nivel 1/07 Intestinos.blend" },
        { "Rinones", "Assets/Modelos_Companero/Nivel 1/08 Rinones.blend" },
        { "Coagulo_Simulado", "Assets/Modelos_Companero/Nivel 1/09 Coagulo.blend" },
        { "Zona_de_Incision", "Assets/Modelos_Companero/Nivel 1/10 Zona de incision.blend" },
        { "Borde_de_tejido_izquierdo", "Assets/Modelos_Companero/Nivel 1/11 Bordes de tejido.blend" },
        { "Borde_de_tejido_derecho", "Assets/Modelos_Companero/Nivel 1/11 Bordes de tejido.blend" }
    };

    // La escena queda preparada automáticamente después de importar el script.
    // Solo vuelve a actuar si detecta que el modelo visual aún no es hijo del
    // objeto interactivo correspondiente.
    [InitializeOnLoadMethod]
    static void PrepararEscenaFinalAutomaticamente()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (SceneManager.GetActiveScene().path != Escena) return;
            var modelo = BuscarEnEscena("Modelo_nuevo_Separador_Abdominal");
            var objetivo = BuscarEnEscena("Separador_Abdominal");
            if (modelo && objetivo && modelo.transform.parent == objetivo.transform) return;
            EjecutarSinPregunta();
        };
    }

    [MenuItem("Medicos VR/Reemplazar modelos visuales del Nivel 1")]
    public static void Ejecutar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EjecutarSinPregunta();
    }

    static void EjecutarSinPregunta()
    {
        var escena = EditorSceneManager.OpenScene(Escena, OpenSceneMode.Single);
        var raizAnterior = GameObject.Find(Raiz);
        if (raizAnterior) Object.DestroyImmediate(raizAnterior);
        var raiz = new GameObject(Raiz);
        Undo.RegisterCreatedObjectUndo(raiz, "Modelos nuevos del Nivel 1");

        foreach (var par in Modelos)
        {
            var objetivo = BuscarEnEscena(par.Key);
            if (!objetivo) continue;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(par.Value);
            if (!prefab) { Debug.LogWarning("No se pudo cargar: " + par.Value); continue; }

            var contenedor = new GameObject("Modelo_nuevo_" + par.Key);
            // El modelo debe seguir al objeto que contiene la lógica de agarre.
            // Si queda fuera de esta jerarquía, visualmente parece que el objeto
            // se agarra, pero la malla permanece en la mesa.
            contenedor.transform.SetParent(objetivo.transform, false);
            contenedor.transform.localPosition = Vector3.zero;
            contenedor.transform.localRotation = Quaternion.identity;
            contenedor.transform.localScale = Vector3.one;
            var modelo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, contenedor.transform);
            modelo.transform.localPosition = Vector3.zero;
            modelo.transform.localRotation = Quaternion.identity;
            modelo.transform.localScale = Vector3.one;

            foreach (var render in objetivo.GetComponentsInChildren<Renderer>(true)) render.enabled = false;
            EditorUtility.SetDirty(contenedor);
        }

        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("Modelos visuales del Nivel 1 reemplazados conservando la lógica de interacción.");
    }

    static GameObject BuscarEnEscena(string nombre)
    {
        foreach (var objeto in Resources.FindObjectsOfTypeAll<GameObject>())
        {
            if (objeto.name != nombre || !objeto.scene.IsValid()) continue;
            if (objeto.hideFlags != HideFlags.None) continue;
            return objeto;
        }
        return null;
    }
}
