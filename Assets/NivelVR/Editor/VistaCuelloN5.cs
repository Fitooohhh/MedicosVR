// Vistas del cuello para revisar guía, tramos y cabeza objetivo, incluyendo
// una simulación de la fase 4 (corte) con los colores y el marcador reales.
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class VistaCuelloN5
{
    public static void Ejecutar()
    {
        try
        {
            var escena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/NivelVR/Escenas/Nivel_5_Estabilizacion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);

            // Monta el nivel para que existan la guía y los tres tramos de corte.
            var control = UnityEngine.Object.FindObjectOfType<ControlNivelVR>();
            if (control != null)
            {
                var metodo = typeof(ControlNivelVR).GetMethod("PrepararNivelCinco",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                metodo.Invoke(control, null);
                Debug.Log("[VistaCuello] PrepararNivelCinco ok");
            }

            var camGo = new GameObject("CamDiag2");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.12f, 0.14f);
            cam.fieldOfView = 55f;

            Vector3 objetivo = new Vector3(-0.083f, 1.306f, -0.039f);

            // Puntos desde los que el jugador realmente trabaja el cuello.
            Vector3[] vistas =
            {
                new Vector3(-0.083f, 2.35f, -1.15f),
                new Vector3(0.95f, 1.60f, 0.35f),
                new Vector3(-1.05f, 1.58f, -0.35f),
                new Vector3(0f, 1.55f, -1.35f)
            };
            string[] nombres = { "vista_superior_cuello.png", "vista_mesa_der.png", "vista_lado_izq.png", "vista_cabeza_cerca.png" };

            for (int i = 0; i < vistas.Length; i++)
            {
                camGo.transform.position = vistas[i];
                camGo.transform.LookAt(objetivo);
                Renderizar(cam, Path.Combine("Temp", nombres[i]), 1000, 750);
                Debug.Log("[VistaCuello] " + nombres[i]);
            }

            // Vista del jugador desde el punto de aparición.
            camGo.transform.position = new Vector3(0f, 1.62f, -2.4f);
            camGo.transform.LookAt(objetivo);
            cam.fieldOfView = 55f;
            Renderizar(cam, Path.Combine("Temp", "ojo_jugador_normal.png"), 1280, 720);
            cam.fieldOfView = 22f;
            Renderizar(cam, Path.Combine("Temp", "ojo_jugador_zoom.png"), 1280, 720);
            cam.fieldOfView = 55f;

            // Simula la fase 4 a mitad de camino: tramo 1 cortado, tramo 2 en curso.
            if (control != null)
            {
                var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                typeof(ControlNivelVR).GetField("paso", flags).SetValue(control, 4);
                typeof(ControlNivelVR).GetField("bisturiTomadoCuello", flags).SetValue(control, true);
                typeof(ControlNivelVR).GetField("tramoCorteCuello", flags).SetValue(control, 1);
                typeof(ControlNivelVR).GetField("progresoCorteCuello", flags).SetValue(control, 0.03f);
                foreach (string m in new[] { "ActualizarColoresTramosCuello", "ActualizarMarcadorCuello", "ActualizarPanelFasesCuello", "ActualizarEstado" })
                {
                    var mi = typeof(ControlNivelVR).GetMethod(m, flags);
                    if (mi == null) { Debug.Log("[VistaCuello] falta metodo " + m); continue; }
                    if (m == "ActualizarEstado") mi.Invoke(control, new object[] { "FASE 4/10 · Tramo 2/3 · corte al 55% · sigue la línea con suavidad" });
                    else mi.Invoke(control, null);
                }
                var campo = typeof(ControlNivelVR).GetField("estadoPanelCuello", flags);
                var linea = campo != null ? campo.GetValue(control) as TextMesh : null;
                Debug.Log("[VistaCuello] linea panel = " + (linea ? "\"" + linea.text + "\"" : "NULL") +
                    " | paso=" + typeof(ControlNivelVR).GetField("paso", flags).GetValue(control));
                foreach (string n in new[] { "vista_mesa_der.png", "vista_lado_izq.png", "ojo_jugador_zoom.png" })
                {
                    string destino = Path.Combine("Temp", "fase4_" + n);
                    Vector3 pos = n.StartsWith("ojo") ? new Vector3(0f, 1.62f, -2.4f)
                        : n.Contains("mesa") ? new Vector3(0.95f, 1.60f, 0.35f)
                        : new Vector3(-1.05f, 1.58f, -0.35f);
                    camGo.transform.position = pos;
                    camGo.transform.LookAt(objetivo);
                    if (n.StartsWith("ojo")) { cam.fieldOfView = 22f; Renderizar(cam, destino, 1280, 720); cam.fieldOfView = 55f; }
                    else Renderizar(cam, destino, 1000, 750);
                    Debug.Log("[VistaCuello] " + destino);
                }

                // Simula la fase 6: aparecen las tres uniones y una ya seccionada.
                typeof(ControlNivelVR).GetField("paso", flags).SetValue(control, 6);
                typeof(ControlNivelVR).GetField("pinzaTomadaCuello", flags).SetValue(control, true);
                typeof(ControlNivelVR).GetField("adherenciaActual", flags).SetValue(control, 1);
                foreach (string m in new[] { "ActualizarProcedimientoCuello", "ActualizarColoresTramosCuello", "ActualizarMarcadorCuello", "ActualizarPanelFasesCuello" })
                {
                    var mi = typeof(ControlNivelVR).GetMethod(m, flags);
                    if (mi != null) mi.Invoke(control, null);
                }
                var u1 = GameObject.Find("Union_de_tejido_1");
                var u2 = GameObject.Find("Union_de_tejido_2");
                Debug.Log("[VistaCuello] uniones activas: u1=" + (u1 ? u1.activeInHierarchy : false) + " u2=" + (u2 ? u2.activeInHierarchy : false));
                foreach (string n in new[] { "vista_lado_izq.png", "vista_mesa_der.png" })
                {
                    Vector3 pos = n.Contains("mesa") ? new Vector3(0.95f, 1.60f, 0.35f) : new Vector3(-1.05f, 1.58f, -0.35f);
                    camGo.transform.position = pos;
                    camGo.transform.LookAt(objetivo);
                    string destino = Path.Combine("Temp", "fase6_" + n);
                    Renderizar(cam, destino, 1000, 750);
                    Debug.Log("[VistaCuello] " + destino);
                }
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[VistaCuello] " + e);
        }
        finally
        {
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }

    static string Ruta(string nombre)
    {
        // Fuera de Temp: Unity limpia archivos suyos al cerrar y se lleva los renders.
        return Path.Combine(Environment.CurrentDirectory, "salidas_nivel5", nombre);
    }

    static void Renderizar(Camera cam, string salida, int ancho, int alto)
    {
        var rt = new RenderTexture(ancho, alto, 24);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = prev;
        RenderTexture.active = rt;
        var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        rt.Release();
        string completa = Ruta(Path.GetFileName(salida));
        Directory.CreateDirectory(Path.GetDirectoryName(completa));
        File.WriteAllBytes(completa, tex.EncodeToPNG());
        Debug.Log("[VistaCuello] escrito " + completa);
        UnityEngine.Object.DestroyImmediate(tex);
    }
}
