using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Diagnóstico en modo lote del Nivel 5: modelos disponibles y cabeza pequeña.
public static class VerificarNivel5
{
    public static void Ejecutar()
    {
        var sb = new System.Text.StringBuilder();
        string[] rutas =
        {
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Bisturi.fbx",
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Pinza_Hemostatica.fbx",
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Mesa_Instrumental.fbx",
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Tijeras_Quirurgicas.fbx",
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Monitor_Signos_Vitales.fbx",
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Paciente_Mujer_LowPoly.fbx",
            "Assets/Resources/Nivel3/Bandeja.fbx",
            "Assets/Resources/Nivel5/Bisturi_cervical.blend",
            "Assets/Resources/Nivel5/Pinza_cervical.blend",
            "Assets/Resources/Nivel5/Gasa_cuello.blend",
            "Assets/Resources/Nivel5/Carrito_instrumental.blend",
            "Assets/Modelos_Companero/Nivel 5/01 Bandeja para pieza.blend",
            "Assets/Modelos_Companero/Nivel 5/02 Pinza para pieza.blend",
            "Assets/Modelos_Companero/Nivel 5/03 Instrumento de corte.blend",
            "Assets/Modelos_Companero/Nivel 5/04 Gasa de cuello.blend",
            "Assets/Modelos_Companero/Nivel 5/05 Venda y aposito.blend",
            "Assets/Modelos_Companero/Nivel 5/06 Recipiente de descarte.blend",
            "Assets/Modelos_Companero/Nivel 5/09 Carrito instrumental.blend",
            "Assets/Modelos_Companero/Nivel 5/12 Soporte de paciente.blend"
        };
        foreach (string ruta in rutas)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (asset == null) { sb.AppendLine("NO  " + ruta); continue; }
            var filtros = asset.GetComponentsInChildren<MeshFilter>(true);
            int tri = filtros.Where(f => f.sharedMesh).Sum(f => f.sharedMesh.triangles.Length / 3);
            sb.AppendLine("OK  " + ruta + "  piezas=" + filtros.Length + " triangulos=" + tri);
        }

        foreach (string nombre in new[] { "Nivel5/Bisturi_cervical", "Nivel5/Pinza_cervical", "Nivel5/Gasa_cuello", "Nivel5/Carrito_instrumental" })
        {
            var cargado = Resources.Load<GameObject>(nombre);
            sb.AppendLine((cargado != null ? "Resources OK  " : "Resources NO  ") + nombre);
        }

        string escena = "Assets/NivelVR/Escenas/Nivel_5_Estabilizacion.unity";
        var abierta = EditorSceneManager.OpenScene(escena, OpenSceneMode.Single);
        foreach (string nombre in new[] { "Cabeza_objetivo_extirpacion", "Cabeza_pequena", "Pelo_cabeza_pequena", "Modelo_paciente_integrado", "Cabeza", "Panel_de_titulo" })
        {
            var t = abierta.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x => x.name == nombre);
            if (t == null) { sb.AppendLine("ESCENA NO ENCONTRADA " + nombre); continue; }
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) { sb.AppendLine("ESCENA " + nombre + " pos=" + t.position + " sin render"); continue; }
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            sb.AppendLine("ESCENA " + nombre + " centro=" + b.center + " tam=" + b.size + " activo=" + t.gameObject.activeInHierarchy);
        }
        var ctrl = abierta.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<ControlNivelVR>(true)).FirstOrDefault();
        sb.AppendLine("ControlNivelVR presente=" + (ctrl != null) + " secuencia=" + (ctrl != null && ctrl.secuencia != null ? string.Join("/", ctrl.secuencia) : "-"));

        File.WriteAllText("Temp/verificar_nivel5.txt", sb.ToString());
        Debug.Log("VerificarNivel5 completado");
    }
}
