// Mide el tamaño real en pantalla de los TextMesh del Nivel 5 renderizándolos:
// TextMesh solo genera su malla al dibujar, así que se pinta cada candidato y se
// mide el bounding box de la tinta. Da el ancho/alto en unidades de mundo, que es
// lo que luego se ve en el visor.
// Salida: salida_textos_nivel5.txt
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class TextoCuelloN5
{
    const int Lado = 512;          // render cuadrado
    const float Distancia = 2f;    // metros entre cámara y texto
    const float Fov = 55f;         // grados verticales

    public static void Ejecutar()
    {
        StringBuilder sb = new StringBuilder();
        Camera cam = null;
        try
        {
            float altoVisible = 2f * Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * Distancia; // metros en vertical

            var camGo = new GameObject("CamMedida");
            cam = camGo.AddComponent<Camera>();
            cam.transform.position = new Vector3(0f, 1000f, 0f);   // fuera de la escena
            cam.transform.rotation = Quaternion.identity;          // mira hacia +z
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.fieldOfView = Fov;
            cam.aspect = 1f;
            cam.nearClipPlane = 0.01f;
            cam.farClipPlane = 50f;

            float pxAMetro = altoVisible / Lado;

            sb.AppendLine("=== Tamaño real de los textos del Nivel 5 (medido sobre render) ===");
            sb.AppendLine("cámara a " + Distancia.ToString("F1") + " m, FOV " + Fov + "°, render " + Lado + "x" + Lado
                + " → 1 px = " + pxAMetro.ToString("F5") + " m");
            sb.AppendLine("burbuja: va a 1 m de los ojos; panel: escala (3,75, 1,18, 0,09)");
            sb.AppendLine();

            string burbujaLarga = "FASE 4/10 · Mantén el gatillo y recorre despacio el tramo naranja actual";
            string burbujaMedia = "FASE 4/10 · Tramo 2/3 · corte al 55% · sigue la línea";
            string burbujaCorta = "FASE 1/10 · Apunta a la alarma y pulsa gatillo";
            string columna = "FASE 3  Tomar bisturí de precisión";
            string columnaLarga = "FASE 4  Cortar la guía en 3 tramos";
            string estado = "FASE ACTUAL: 4/10 · Cortar la guía en 3 tramos · estabilidad 87%";
            string titulo = "NIVEL 5 · EXTIRPACIÓN CERVICAL";

            sb.AppendLine("--- burbuja de instrucciones (1 m de los ojos) ---");
            Medir(sb, cam, pxAMetro, "ACTUAL   .004/52 1 línea", burbujaLarga, .004f, 52, null);
            Medir(sb, cam, pxAMetro, "ACTUAL   .004/52 media  ", burbujaMedia, .004f, 52, null);
            Medir(sb, cam, pxAMetro, "PROPUESTA .007/60 1 línea", burbujaLarga, .007f, 60, null);
            Medir(sb, cam, pxAMetro, "PROPUESTA .007/60 2 líneas", "FASE 4/10 · Mantén el gatillo y\nrecorre despacio el tramo naranja", .007f, 60, null);
            Medir(sb, cam, pxAMetro, "PROPUESTA .008/64 2 líneas", "FASE 4/10 · Mantén el gatillo y\nrecorre despacio el tramo naranja", .008f, 64, null);
            Medir(sb, cam, pxAMetro, "PROPUESTA .009/68 2 líneas", "FASE 4/10 · Mantén el gatillo y\nrecorre despacio el tramo naranja", .009f, 68, null);
            sb.AppendLine();

            sb.AppendLine("--- columnas del panel (dentro del panel escalado) ---");
            Vector3 escalaPanel = new Vector3(3.75f, 1.18f, 0.09f);
            Medir(sb, cam, pxAMetro, "ACTUAL   .0105/64", columna, .0105f, 64, escalaPanel);
            Medir(sb, cam, pxAMetro, "ACTUAL   .0105/64 larga", columnaLarga, .0105f, 64, escalaPanel);
            Medir(sb, cam, pxAMetro, "PROPUESTA .012/68", columna, .012f, 68, escalaPanel);
            Medir(sb, cam, pxAMetro, "PROPUESTA .012/68 larga", columnaLarga, .012f, 68, escalaPanel);
            Medir(sb, cam, pxAMetro, "PROPUESTA .0135/72 larga", columnaLarga, .0135f, 72, escalaPanel);
            sb.AppendLine("  columna centrada en x=-0,26 · divisor en x=0 → disponible hasta 0,26 de ancho");
            sb.AppendLine();

            sb.AppendLine("--- línea de estado del panel ---");
            Medir(sb, cam, pxAMetro, "ACTUAL   .009/60", estado, .009f, 60, escalaPanel);
            Medir(sb, cam, pxAMetro, "PROPUESTA .0115/70", estado, .0115f, 70, escalaPanel);
            Medir(sb, cam, pxAMetro, "PROPUESTA .013/76", estado, .013f, 76, escalaPanel);
            sb.AppendLine("  centrada en y=-0,356 · borde inferior del panel en y=-0,5 → disponible 0,144 de alto");
            sb.AppendLine();

            sb.AppendLine("--- etiquetas de la mesa (tamaño ya en mundo) ---");
            Medir(sb, cam, pxAMetro, "ACTUAL   .0028/48", "BISTURÍ", .0028f, 48, null);
            Medir(sb, cam, pxAMetro, "PROPUESTA .0042/56", "BISTURÍ", .0042f, 56, null);
            Medir(sb, cam, pxAMetro, "PROPUESTA .005/60", "BISTURÍ", .005f, 60, null);
            sb.AppendLine();

            sb.AppendLine("--- título del panel ---");
            Medir(sb, cam, pxAMetro, "ACTUAL   .011/72", titulo, .011f, 72, escalaPanel);
        }
        catch (Exception e)
        {
            sb.AppendLine("EXCEPCION " + e);
        }
        finally
        {
            if (cam) UnityEngine.Object.DestroyImmediate(cam.gameObject);
            File.WriteAllText(Path.Combine(Environment.CurrentDirectory, "salida_textos_nivel5.txt"), sb.ToString());
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }

    // Pinta el texto en blanco sobre negro y devuelve su recuadro en unidades de mundo.
    static void Medir(StringBuilder sb, Camera cam, float pxAMetro, string etiqueta,
        string texto, float characterSize, int fontSize, Vector3? escalaPadre)
    {
        var raiz = new GameObject("calibracion");
        try
        {
            raiz.transform.position = cam.transform.position + cam.transform.forward * Distancia;
            raiz.transform.rotation = cam.transform.rotation;
            if (escalaPadre.HasValue) raiz.transform.localScale = escalaPadre.Value;

            var go = new GameObject("texto");
            go.transform.SetParent(raiz.transform, false);
            var tm = go.AddComponent<TextMesh>();
            if (go.GetComponent<MeshFilter>() == null) go.AddComponent<MeshFilter>();
            tm.text = texto;
            tm.characterSize = characterSize;
            tm.fontSize = fontSize;
            tm.fontStyle = FontStyle.Bold;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.white;

            int anchoPx, altoPx;
            if (!PintarTinta(cam, out anchoPx, out altoPx))
            {
                sb.AppendLine(etiqueta + " -> SIN TINTA (no se pintó)");
                return;
            }
            float anchoM = anchoPx * pxAMetro;
            float altoM = altoPx * pxAMetro;
            int lineas = 1;
            foreach (char ch in texto) if (ch == '\n') lineas++;
            sb.AppendLine(etiqueta
                + " -> ancho=" + anchoM.ToString("F3") + " m  alto=" + altoM.ToString("F3") + " m"
                + "  (" + anchoPx + "x" + altoPx + " px, " + lineas + " línea/s)"
                + " | ángulo a 1 m=" + (2f * Mathf.Atan(anchoM * 0.5f) * Mathf.Rad2Deg).ToString("F1") + "°");
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(raiz);
        }
    }

    // Devuelve el recuadro (en píxeles) de los píxeles claros del render.
    static bool PintarTinta(Camera cam, out int anchoPx, out int altoPx)
    {
        anchoPx = 0; altoPx = 0;
        var rt = new RenderTexture(Lado, Lado, 24);
        var prev = cam.targetTexture;
        cam.targetTexture = rt;
        cam.Render();
        cam.targetTexture = prev;
        RenderTexture.active = rt;
        var tex = new Texture2D(Lado, Lado, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Lado, Lado), 0, 0);
        tex.Apply();
        RenderTexture.active = null;
        rt.Release();

        int minX = Lado, maxX = -1, minY = Lado, maxY = -1;
        Color[] px = tex.GetPixels();
        for (int y = 0; y < Lado; y++)
        {
            for (int x = 0; x < Lado; x++)
            {
                Color c = px[y * Lado + x];
                if (c.r + c.g + c.b < 0.75f) continue;   // negro = fondo
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
        }
        UnityEngine.Object.DestroyImmediate(tex);
        if (maxX < minX || maxY < minY) return false;
        anchoPx = maxX - minX + 1;
        altoPx = maxY - minY + 1;
        return true;
    }
}
