// Volcado de posiciones/tamaños de los objetos del cuello tras montar PrepararNivelCinco.
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class ReporteCuelloN5
{
    public static void Ejecutar()
    {
        var sb = new StringBuilder();
        try
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/NivelVR/Escenas/Nivel_5_Estabilizacion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);

            var control = Object.FindObjectOfType<ControlNivelVR>();
            if (control != null)
            {
                var metodo = typeof(ControlNivelVR).GetMethod("PrepararNivelCinco",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                metodo.Invoke(control, null);
                sb.AppendLine("PrepararNivelCinco ok");
            }

            var cam = Object.FindObjectOfType<Camera>();
            sb.AppendLine("camara=" + (cam ? cam.transform.position.ToString("F3") : "ninguna"));

            string[] nombres =
            {
                "Cabeza_objetivo_extirpacion", "Guia_de_incision_cuello",
                "Tramo_de_guia_1", "Tramo_de_guia_2", "Tramo_de_guia_3",
                "Zona_de_estabilizacion_cuello", "Union_de_tejido_1", "Union_de_tejido_2", "Union_de_tejido_3",
                "Zona_de_cierre_cuello", "Vendaje_de_cuello", "Bandeja_de_retiro"
            };
            foreach (string n in nombres)
            {
                var t = Object.FindObjectOfType<Transform>() == null ? null : Buscar(n);
                if (t == null) { sb.AppendLine("FALTA " + n); continue; }
                Bounds b = new Bounds(t.position, Vector3.zero);
                bool hay = false;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled) continue;
                    if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds);
                }
                sb.AppendLine(n + " pos=" + t.position.ToString("F3") + " escala=" + t.lossyScale.ToString("F3") +
                    (hay ? " boundsC=" + b.center.ToString("F3") + " tam=" + b.size.ToString("F3") : " SIN RENDER"));
            }

            // Modelo de la paciente: dónde quedan su cabeza y su cuello reales.
            foreach (var tr in Object.FindObjectsOfType<Transform>())
            {
                string nm = tr.name.ToLowerInvariant();
                if (!(nm.Contains("cabeza") || nm.Contains("cuello") || nm.Contains("cabeza"))) continue;
                var rs = tr.GetComponents<Renderer>();
                if (rs.Length == 0) continue;
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                sb.AppendLine("MODELO " + tr.name + " pos=" + tr.position.ToString("F3") +
                    " boundsC=" + b.center.ToString("F3") + " tam=" + b.size.ToString("F3"));
            }
        }
        catch (System.Exception e)
        {
            sb.AppendLine("EXCEPCION " + e);
        }
        finally
        {
            File.WriteAllText(Path.Combine(System.Environment.CurrentDirectory, "salida_reporte_cuello.txt"), sb.ToString());
            Debug.Log("[ReporteCuello] escrito salida_reporte_cuello.txt");
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }

    static Transform Buscar(string nombre)
    {
        foreach (var t in Object.FindObjectsOfType<Transform>(true))
            if (t.name == nombre) return t;
        return null;
    }
}
