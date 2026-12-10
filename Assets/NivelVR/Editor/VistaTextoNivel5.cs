// Renderiza lo que de verdad verá el jugador en el Nivel 5: la burbuja de
// instrucciones pegada a su cámara, el panel de fases con la línea de estado y la
// esfera indicadora del objetivo de cada fase. Además mide el tamaño real en mundo
// de cada texto (malla ya generada al pintar) y su ángulo visto desde los ojos.
// Salidas: salidas_nivel5/texto_*.png · log con [VistaTexto]
using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class VistaTextoNivel5
{
    static readonly BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;

    public static void Ejecutar()
    {
        try
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/NivelVR/Escenas/Nivel_5_Estabilizacion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);

            var c = UnityEngine.Object.FindObjectOfType<ControlNivelVR>();
            if (c == null) { Debug.LogError("[VistaTexto] sin ControlNivelVR"); return; }

            // El nivel 5 se activa en Start(), que en modo batch no se ejecuta: se
            // marca aquí para que ActualizarEstado use la burbuja (partir texto y
            // ajustar el fondo) igual que en el visor.
            Set(c, "esNivelCinco", true);
            typeof(ControlNivelVR).GetMethod("PrepararNivelCinco", F).Invoke(c, null);

            var campoCamara = typeof(ControlNivelVR).GetField("camara", F);
            var camaraJugador = campoCamara != null ? campoCamara.GetValue(c) as Transform : null;
            Vector3 ojo = camaraJugador ? camaraJugador.position : new Vector3(0f, 1.62f, -2.4f);
            Quaternion giro = camaraJugador ? camaraJugador.rotation : Quaternion.identity;
            Debug.Log("[VistaTexto] ojo jugador=" + ojo + " giro=" + giro.eulerAngles);

            var camGo = new GameObject("CamTexto");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.1f, 0.12f);
            cam.fieldOfView = 55f;

            string instruccion4 = "FASE 4/10 · Mantén el gatillo y recorre despacio el tramo naranja actual";

            // --- Fase 4 (corte): burbuja, panel y esfera sobre el tramo actual ----
            Set(c, "paso", 4);
            Set(c, "bisturiTomadoCuello", true);
            Set(c, "tramoCorteCuello", 1);
            Llama(c, "ActualizarColoresTramosCuello");
            Llama(c, "ActualizarMarcadorCuello");
            Llama(c, "ActualizarPanelFasesCuello");
            Llama(c, "ActualizarEstado", instruccion4);

            // Vista del jugador tal cual: la burbuja cuelga de su cámara.
            camGo.transform.position = ojo;
            camGo.transform.rotation = giro;
            Render(cam, "texto_fase4_ojo.png", 1280, 720);

            // La malla del texto ya existe tras pintar: ahora sí se puede ajustar el
            // fondo de la burbuja al tamaño real (en el visor pasa a la primera).
            Llama(c, "ActualizarEstado", instruccion4);
            InformarBurbuja();

            camGo.transform.rotation = giro;
            Render(cam, "texto_fase4_ojo.png", 1280, 720);
            camGo.transform.LookAt(new Vector3(-0.083f, 1.306f, -0.039f));
            Render(cam, "texto_fase4_mira_cuello.png", 1280, 720);
            cam.fieldOfView = 26f;
            Render(cam, "texto_fase4_cerca.png", 1280, 720);
            cam.fieldOfView = 55f;

            // El panel de fases, mirado de frente desde la posición del jugador.
            camGo.transform.position = ojo;
            camGo.transform.LookAt(new Vector3(0f, 2.57f, 3.72f));
            Render(cam, "texto_panel_fases.png", 1280, 720);

            // Mesa de instrumental con las etiquetas, vista del jugador.
            camGo.transform.position = ojo;
            camGo.transform.LookAt(new Vector3(1.009f, 0.95f, 0.208f));
            Render(cam, "texto_mesa_etiquetas.png", 1280, 720);

            MedirTextos(c, ojo);

            // --- Fase 3: la esfera debe señalar el bisturí sobre la mesa ---------
            Set(c, "paso", 3);
            Llama(c, "ActualizarMarcadorCuello");
            Llama(c, "ActualizarPanelFasesCuello");
            Llama(c, "ActualizarEstado", "FASE 3/10 · Apunta al bisturí y usa grip derecho");
            Informar();
            camGo.transform.position = ojo;
            camGo.transform.rotation = giro;
            Render(cam, "texto_fase3_ojo.png", 1280, 720);

            // --- Fase 9: la esfera debe señalar el cuello (zona de cierre) -------
            Set(c, "paso", 9);
            Llama(c, "ActualizarMarcadorCuello");
            Llama(c, "ActualizarPanelFasesCuello");
            Llama(c, "ActualizarEstado", "FASE 9/10 · Apunta al apósito y mantenlo sobre el cuello");
            Informar();
            camGo.transform.position = ojo;
            camGo.transform.rotation = giro;
            Render(cam, "texto_fase9_ojo.png", 1280, 720);
            camGo.transform.LookAt(new Vector3(0f, 1.3f, 0f));
            Render(cam, "texto_fase9_cuello.png", 1280, 720);

            Debug.Log("[VistaTexto] listo");
        }
        catch (Exception e)
        {
            Debug.LogError("[VistaTexto] " + e);
        }
        finally
        {
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }

    // Tamaño de los textos del nivel y el ángulo que ocupan vistos desde los ojos.
    // En modo batch la malla del TextMesh no existe, así que se usa la fórmula
    // medida sobre renders: ancho ≈ caracteres × characterSize × fontSize × 0,0475.
    static void MedirTextos(ControlNivelVR c, Vector3 ojo)
    {
        Debug.Log("[VistaTexto] --- tamaño estimado de los textos (mundo) ---");
        string[] nombres =
        {
            "Texto_burbuja_fases", "Fases_extirpacion_1", "Fases_extirpacion_2",
            "Estado_fase_actual", "Titulo_del_nivel",
            "Etiqueta_instrumental_BISTURÍ", "Etiqueta_instrumental_PINZA", "Etiqueta_instrumental_APÓSITO"
        };
        foreach (string n in nombres)
        {
            var go = GameObject.Find(n);
            if (go == null) { Debug.Log("[VistaTexto] " + n + " = NO EXISTE"); continue; }
            var tm = go.GetComponent<TextMesh>();
            if (tm == null) { Debug.Log("[VistaTexto] " + n + " = sin TextMesh"); continue; }
            string[] lineas = tm.text.Split('\n');
            int max = 0;
            foreach (var l in lineas) max = Mathf.Max(max, l.Length);
            float ancho = max * tm.characterSize * tm.fontSize * .0475f;
            float alto = lineas.Length * tm.characterSize * tm.fontSize * .097f * tm.lineSpacing;
            // Centro aproximado del texto en mundo (los del panel no están parentados).
            Vector3 centro = go.transform.position;
            float dist = Vector3.Distance(ojo, centro);
            float angAncho = 2f * Mathf.Atan(ancho * 0.5f / Mathf.Max(0.01f, dist)) * Mathf.Rad2Deg;
            float angAlto = 2f * Mathf.Atan(alto * 0.5f / Mathf.Max(0.01f, dist)) * Mathf.Rad2Deg;
            Debug.Log("[VistaTexto] " + n
                + " ancho=" + ancho.ToString("F3") + " m alto=" + alto.ToString("F3") + " m"
                + " | pos=" + centro.ToString("F2")
                + " | yaw=" + go.transform.eulerAngles.y.ToString("F0") + "°"
                + " | dist=" + dist.ToString("F2") + " m"
                + " | ángulo=" + angAncho.ToString("F1") + "° x " + angAlto.ToString("F1") + "°");
        }
        Debug.Log("[VistaTexto] -------------------------------------");
    }

    static Bounds EnMundo(Transform t, Bounds local)
    {
        bool hay = false;
        Bounds b = new Bounds();
        for (int i = 0; i < 8; i++)
        {
            Vector3 c = local.center + Vector3.Scale(local.extents,
                new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
            Vector3 w = t.TransformPoint(c);
            if (!hay) { b = new Bounds(w, Vector3.zero); hay = true; } else b.Encapsulate(w);
        }
        return b;
    }

    static void Informar()
    {
        var marcador = GameObject.Find("Marcador_objetivo_nivel_5");
        Debug.Log("[VistaTexto] marcador=" + (marcador ? marcador.transform.position.ToString("F3") + " escala=" + marcador.transform.localScale.x.ToString("F3") : "NO EXISTE"));
        var burbuja = GameObject.Find("Burbuja_instrucciones_Nivel_5");
        if (burbuja)
        {
            var texto = burbuja.GetComponentInChildren<TextMesh>();
            var fondo = GameObject.Find("Fondo_burbuja_fases");
            Debug.Log("[VistaTexto] burbuja texto=" + (texto ? "\"" + texto.text.Replace("\n", " / ") + "\"" : "sin texto")
                + " | tamano=" + (texto ? texto.characterSize.ToString("F4") + "/" + texto.fontSize : "-")
                + " | fondo=" + (fondo ? fondo.transform.localScale.ToString("F3") : "sin fondo"));
        }
        else Debug.Log("[VistaTexto] burbuja NO EXISTE");
    }

    static void InformarBurbuja() { Informar(); }

    static void Set(object c, string campo, object valor)
    {
        var f = typeof(ControlNivelVR).GetField(campo, F);
        if (f == null) { Debug.LogError("[VistaTexto] falta campo " + campo); return; }
        f.SetValue(c, valor);
    }

    static void Llama(object c, string metodo, params object[] args)
    {
        var m = typeof(ControlNivelVR).GetMethod(metodo, F);
        if (m == null) { Debug.LogError("[VistaTexto] falta metodo " + metodo); return; }
        m.Invoke(c, args);
    }

    static void Render(Camera cam, string nombre, int ancho, int alto)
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
        string carpeta = Path.Combine(Environment.CurrentDirectory, "salidas_nivel5");
        Directory.CreateDirectory(carpeta);
        string completa = Path.Combine(carpeta, nombre);
        File.WriteAllBytes(completa, tex.EncodeToPNG());
        Debug.Log("[VistaTexto] escrito " + completa);
        UnityEngine.Object.DestroyImmediate(tex);
    }
}
