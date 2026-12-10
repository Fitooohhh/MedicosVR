using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Diagnóstico visual del Nivel 5 en modo lote: vistas de la escena,
// orientación de los textos y tamaño real de los modelos candidatos.
public static class DiagnosticoVisualNivel5
{
    public static void Ejecutar()
    {
        var sb = new System.Text.StringBuilder();

        // 1) Tamaño real de los modelos que se van a usar en el nivel.
        string[] modelos =
        {
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Bisturi.fbx",
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Pinza_Hemostatica.fbx",
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Mesa_Instrumental.fbx",
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Monitor_Signos_Vitales.fbx",
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Camilla_Emergencia.fbx",
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Tanque_Oxigeno.fbx",
            "Assets/Modelos_MEDIVR/FBX_Para_Unity/Desfibrilador.fbx",
            "Assets/Resources/Nivel5/Bisturi_cervical.blend",
            "Assets/Resources/Nivel5/Pinza_cervical.blend",
            "Assets/Resources/Nivel5/Gasa_cuello.blend",
            "Assets/Resources/Nivel5/Carrito_instrumental.blend",
            "Assets/Modelos_Companero/Nivel 5/01 Bandeja para pieza.blend",
            "Assets/Modelos_Companero/Nivel 5/05 Venda y aposito.blend",
            "Assets/Modelos_Companero/Nivel 5/06 Recipiente de descarte.blend",
            "Assets/Modelos_Companero/Nivel 5/10 Luz de alerta.blend",
            "Assets/Modelos_Companero/Nivel 5/12 Soporte de paciente.blend",
            "Assets/Modelos_Companero/Nivel 5/13 Mascarilla de anestesia.blend"
        };
        foreach (string ruta in modelos)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (asset == null) { sb.AppendLine("NO  " + ruta); continue; }
            var temp = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            var rs = temp.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) { Object.DestroyImmediate(temp); sb.AppendLine("SIN RENDER  " + ruta); continue; }
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            sb.AppendLine("MODELO " + Path.GetFileName(ruta) + " tam=" + b.size.ToString("F3") + " piezas=" + rs.Length);
            Object.DestroyImmediate(temp);
        }

        // 2) Escena actual: dónde queda la cabeza pequeña y qué hay alrededor.
        var escena = EditorSceneManager.OpenScene("Assets/NivelVR/Escenas/Nivel_5_Estabilizacion.unity", OpenSceneMode.Single);
        foreach (string nombre in new[] { "Cabeza_objetivo_extirpacion", "Cabeza", "Modelo_paciente_integrado", "Alarma_de_emergencia", "Pantalla_activa" })
        {
            var t = escena.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x => x.name == nombre);
            if (t == null) { sb.AppendLine("ESCENA SIN " + nombre); continue; }
            var rs = t.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) { sb.AppendLine("ESCENA " + nombre + " sin render pos=" + t.position); continue; }
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            sb.AppendLine("ESCENA " + nombre + " centro=" + b.center.ToString("F3") + " tam=" + b.size.ToString("F3"));
        }

        // 3) Render de la vista del jugador y de la cabeza.
        Renderizar(new Vector3(0f, 1.62f, -2.4f), Quaternion.identity, "Temp/vista_jugador.png", 1280, 720);
        Vector3 cara = new Vector3(-0.08f, 1.31f, -0.04f);
        Vector3 posicion = cara + new Vector3(0.15f, 0.22f, -0.55f);
        Renderizar(posicion, Mirar(posicion, cara), "Temp/vista_cabeza.png", 960, 720);
        Renderizar(new Vector3(0f, 2.6f, 1.2f), Mirar(new Vector3(0f, 2.6f, 1.2f), new Vector3(0f, 2.85f, 3.79f)), "Temp/vista_panel.png", 1280, 500);

        // 4) Orientación de los textos: identidad frente a giro de 180 grados.
        var prueba = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var camPrueba = new GameObject("Cam").AddComponent<Camera>();
        camPrueba.transform.position = new Vector3(0f, 0f, -4f);
        camPrueba.clearFlags = CameraClearFlags.SolidColor;
        camPrueba.backgroundColor = Color.black;
        Texto(prueba, "IDENTIDAD OK", new Vector3(-1.6f, 0.8f, 0f), Quaternion.identity);
        Texto(prueba, "GIRO 180", new Vector3(1.6f, 0.8f, 0f), Quaternion.Euler(0f, 180f, 0f));
        Texto(prueba, "camara en -z mirando a +z", new Vector3(0f, -0.6f, 0f), Quaternion.identity);
        Renderizar(camPrueba, "Temp/orientacion_texto.png", 900, 400);
        Object.DestroyImmediate(camPrueba.gameObject);

        // 5) Medida real de los textos candidatos del panel de fases.
        var escenaPanel = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        MedirTexto(sb, "columna_fases", "FASE 4  Abrir la guía por tramos\nFASE 5  Tomar pinza de disección", .0075f, 54);
        MedirTexto(sb, "titulo", "NIVEL 5 · EXTIRPACIÓN CERVICAL", .011f, 72);
        MedirTexto(sb, "estado", "FASE ACTUAL: 4/10 · Corta por la guía en 3 tramos", .008f, 56);

        // 6) Monta el nivel en tiempo de edición y renderiza el panel ya configurado.
        EditorSceneManager.OpenScene("Assets/NivelVR/Escenas/Nivel_5_Estabilizacion.unity", OpenSceneMode.Single);
        var control = Object.FindObjectOfType<ControlNivelVR>();
        if (control == null)
        {
            sb.AppendLine("ESCENA SIN ControlNivelVR");
        }
        else
        {
            var metodo = typeof(ControlNivelVR).GetMethod("PrepararNivelCinco",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            try
            {
                metodo.Invoke(control, null);
                sb.AppendLine("PrepararNivelCinco ejecutado sin excepciones");
            }
            catch (System.Exception e)
            {
                sb.AppendLine("PrepararNivelCinco EXCEPCION: " + e.InnerException?.Message);
            }
            // Panel ya montado, visto desde la posición del jugador.
            Renderizar(new Vector3(0f, 1.62f, 0.4f), Quaternion.identity, "Temp/panel_montado.png", 1600, 600);
            // Cabeza con la guía y los tres tramos de corte montados.
            Vector3 centroCabeza = new Vector3(-0.08f, 1.31f, -0.04f);
            Vector3 camCabeza = centroCabeza + new Vector3(0.1f, 0.18f, -0.5f);
            Renderizar(camCabeza, Mirar(camCabeza, centroCabeza), "Temp/tramos_corte.png", 1000, 750);
            // Vista real del jugador desde el punto de aparición, mirando a la paciente.
            Vector3 camJugador = new Vector3(0f, 1.62f, -2.4f);
            Renderizar(camJugador, Mirar(camJugador, centroCabeza), "Temp/vista_jugador_corte.png", 1280, 720);
            foreach (var go in Object.FindObjectsOfType<Transform>())
            {
                if (!go.name.StartsWith("Tramo_de_guia_")) continue;
                sb.AppendLine("TRAMO " + go.name + " pos=" + go.position.ToString("F3") + " tam=" + go.lossyScale.ToString("F3"));
            }
            var panel = GameObject.Find("Panel_de_titulo");
            if (panel != null)
            {
                Bounds pb = panel.GetComponent<Renderer>().bounds;
                Vector3 delante = pb.center + new Vector3(0f, 0f, -3.2f);
                Renderizar(delante, Mirar(delante, pb.center), "Temp/panel_cercano.png", 1600, 700);
                sb.AppendLine("PANEL centro=" + pb.center.ToString("F3") + " tam=" + pb.size.ToString("F3"));
            }
            foreach (string n in new[] { "Fases_extirpacion_1", "Fases_extirpacion_2", "Estado_fase_actual", "Titulo_del_nivel" })
            {
                var go = GameObject.Find(n);
                if (go == null) { sb.AppendLine("SIN TEXTO " + n); continue; }
                var tm = go.GetComponent<TextMesh>();
                var r = go.GetComponent<MeshRenderer>();
                sb.AppendLine("TEXTO " + n + " rot=" + go.transform.rotation.eulerAngles.ToString("F1")
                    + " pos=" + go.transform.position.ToString("F3")
                    + " tam=" + (r != null ? r.bounds.size.ToString("F3") : "sin renderer")
                    + " contenido=" + (tm != null ? tm.text.Replace("\n", " | ") : "?"));
            }
        }

        string salida = Path.Combine(System.Environment.CurrentDirectory, "salida_diagnostico_nivel5.txt");
        File.WriteAllText(salida, sb.ToString());
        Debug.Log("DiagnosticoVisualNivel5 completado -> " + salida + "\n" + sb.ToString());
    }

    static Quaternion Mirar(Vector3 desde, Vector3 hacia) => Quaternion.LookRotation(hacia - desde, Vector3.up);

    // Mide el tamaño en mundo de un TextMesh con los parámetros del panel.
    static void MedirTexto(System.Text.StringBuilder sb, string nombre, string contenido, float tamano, int fuente)
    {
        var go = new GameObject("Medir_" + nombre);
        var t = go.AddComponent<TextMesh>();
        t.text = contenido;
        t.characterSize = tamano;
        t.fontSize = fuente;
        t.fontStyle = FontStyle.Bold;
        t.lineSpacing = 1.18f;
        t.anchor = TextAnchor.UpperCenter;
        t.alignment = TextAlignment.Center;
        t.font = RecogerFuente();
        var render = go.GetComponent<MeshRenderer>();
        Bounds b = render.bounds;
        sb.AppendLine("TEXTO " + nombre + " ancho=" + b.size.x.ToString("F3") + " alto=" + b.size.y.ToString("F3"));
        Object.DestroyImmediate(go);
    }

    static void Texto(Scene escena, string contenido, Vector3 posicion, Quaternion giro)
    {
        var go = new GameObject("T");
        SceneManager_Move(escena, go);
        go.transform.SetPositionAndRotation(posicion, giro);
        var t = go.AddComponent<TextMesh>();
        t.text = contenido;
        t.fontSize = 48;
        t.characterSize = 0.06f;
        t.anchor = TextAnchor.MiddleCenter;
        t.alignment = TextAlignment.Center;
        t.color = Color.white;
        t.font = RecogerFuente();
    }

    static Font RecogerFuente()
    {
        var f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }

    static void SceneManager_Move(Scene escena, GameObject go)
    {
        if (go.scene != escena) UnityEditor.SceneManagement.EditorSceneManager.MoveGameObjectToScene(go, escena);
    }

    static void Renderizar(Vector3 posicion, Quaternion giro, string ruta, int ancho, int alto)
    {
        var go = new GameObject("CamCaptura");
        var cam = go.AddComponent<Camera>();
        go.transform.SetPositionAndRotation(posicion, giro);
        Renderizar(cam, ruta, ancho, alto);
        Object.DestroyImmediate(go);
    }

    static void Renderizar(Camera cam, string ruta, int ancho, int alto)
    {
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.09f, 0.11f);
        var textura = new RenderTexture(ancho, alto, 24);
        cam.targetTexture = textura;
        try
        {
            cam.Render();
        }
        catch (System.Exception e)
        {
            // Respaldo: desactivar temporalmente URP para poder capturar con el pipeline clásico.
            var previo = UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline;
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = null;
            cam.Render();
            UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = previo;
            File.AppendAllText("Temp/diagnostico_visual.txt", "\nURP no permitio Render: " + e.Message);
        }
        var anterior = RenderTexture.active;
        RenderTexture.active = textura;
        var captura = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
        captura.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
        captura.Apply();
        File.WriteAllBytes(ruta, captura.EncodeToPNG());
        RenderTexture.active = anterior;
        cam.targetTexture = null;
        Object.DestroyImmediate(textura);
        Object.DestroyImmediate(captura);
    }
}
