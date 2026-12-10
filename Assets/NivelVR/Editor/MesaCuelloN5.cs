// Diagnóstico de la mesa de instrumental del Nivel 5: comprueba que la mesa y las
// tres herramientas existen al arrancar, que cada herramienta se puede apuntar con
// el rayo (colisión + AccionQuirurgica) y que está al alcance del jugador.
// Salida: salida_mesa_cuello.txt
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class MesaCuelloN5
{
    static readonly System.Reflection.BindingFlags F =
        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

    public static void Ejecutar()
    {
        StringBuilder sb = new StringBuilder();
        try
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/NivelVR/Escenas/Nivel_5_Estabilizacion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);

            var c = UnityEngine.Object.FindObjectOfType<ControlNivelVR>();
            if (c == null) { sb.AppendLine("FAIL no hay ControlNivelVR"); Finalizar(sb); return; }

            typeof(ControlNivelVR).GetMethod("PrepararNivelCinco", F).Invoke(c, null);

            Transform cam = (Transform)Get(c, "camara");
            Vector3 origen = cam ? cam.position : new Vector3(0f, 1.62f, -2.4f);
            sb.AppendLine("jugador (camara) = " + Fmt(origen));

            // En modo edición no corre Awake, que es el que crea los colliders de las
            // herramientas. Lo ejecutamos a mano para medir lo que verá el juego.
            string[] nombres = { "Bisturi_de_precision", "Pinza_de_diseccion", "Apósito_estéril" };
            string[] tipos = { "bisturi_cuello", "pinza_cuello", "gasa_cuello" };
            foreach (string n in nombres)
            {
                var go0 = GameObject.Find(n);
                if (go0 == null) continue;
                var nodo = go0.GetComponent<NodoFisicoVR>();
                if (nodo != null && nodo.cuerpo == null)
                    typeof(NodoFisicoVR).GetMethod("Awake", F).Invoke(nodo, null);
            }

            // --- mesa -------------------------------------------------------
            var cartGo = GameObject.Find("Carrito_instrumental_Nivel_5");
            if (cartGo == null) cartGo = GameObject.Find("Mesa_de_instrumental_Nivel_5");
            Bounds mesaB = new Bounds();
            bool hayMesa = false;
            if (cartGo == null) sb.AppendLine("FAIL no existe la mesa");
            else
            {
                mesaB = BoundsDe(cartGo.transform);
                hayMesa = true;
                sb.AppendLine("PASS mesa = " + cartGo.name + " pos=" + Fmt(cartGo.transform.position)
                    + " | tapa y=" + mesaB.max.y.ToString("F2") + " base y=" + mesaB.min.y.ToString("F2")
                    + " | tamaño=" + Fmt(mesaB.size));
                if (mesaB.min.y < -0.05f)
                    sb.AppendLine("AVISO la mesa se hunde " + (-mesaB.min.y).ToString("F2") + " m bajo el suelo");
                if (mesaB.max.y < 0.6f)
                    sb.AppendLine("AVISO la tapa está muy baja: y=" + mesaB.max.y.ToString("F2"));
                if (mesaB.max.y >= 0.85f && mesaB.max.y <= 1.05f)
                    sb.AppendLine("PASS tapa a altura de mesa de instrumental (0,95 m)");
            }

            // --- cama / paciente: ¿se solapa el carrito escalado? -------------
            string[] nombresCama = { "Modelo_paciente_integrado", "Cuerpo_del_paciente", "Sabana_inferior", "Cobija" };
            foreach (string nc in nombresCama)
            {
                var goC = GameObject.Find(nc);
                if (goC == null) continue;
                Bounds cb = BoundsDe(goC.transform);
                sb.AppendLine("cama/paciente " + nc + " x=[" + cb.min.x.ToString("F2") + "," + cb.max.x.ToString("F2")
                    + "] y=[" + cb.min.y.ToString("F2") + "," + cb.max.y.ToString("F2")
                    + "] z=[" + cb.min.z.ToString("F2") + "," + cb.max.z.ToString("F2") + "]");
                if (hayMesa && Solapan(mesaB, cb))
                    sb.AppendLine("FAIL el carrito se solapa con " + nc);
            }

            // --- herramientas ----------------------------------------------
            for (int i = 0; i < nombres.Length; i++)
            {
                var go = GameObject.Find(nombres[i]);
                if (go == null) { sb.AppendLine("FAIL " + nombres[i] + " no existe"); continue; }

                bool col = go.GetComponent<Collider>() != null || go.GetComponentInChildren<Collider>() != null;
                bool rb = go.GetComponent<Rigidbody>() != null;
                bool nod = go.GetComponent<NodoFisicoVR>() != null;
                var acc = go.GetComponent<AccionQuirurgica>();
                Bounds hb = BoundsDe(go.transform);

                sb.AppendLine((col && rb && nod && acc != null ? "PASS " : "FAIL ") + nombres[i]
                    + " pos=" + Fmt(go.transform.position)
                    + " | collider=" + col + " rigidbody=" + rb + " nodo=" + nod
                    + " accion=" + (acc ? acc.tipo : "ninguna")
                    + " | y=[" + hb.min.y.ToString("F2") + "," + hb.max.y.ToString("F2") + "]");

                if (cartGo != null)
                {
                    float tapa = BoundsDe(cartGo.transform).max.y;
                    float hueco = hb.min.y - tapa;
                    sb.AppendLine("   " + nombres[i] + (hueco >= -0.03f && hueco <= 0.12f ? " PASS" : " AVISO")
                        + " apoyada sobre la tapa: hueco=" + hueco.ToString("F3") + " m");
                }

                // ¿Se puede apuntar desde el jugador? Mismo rayo que usa el juego.
                Physics.SyncTransforms();
                Ray r = new Ray(origen, (hb.center - origen).normalized);
                var hits = Physics.RaycastAll(r, 4.5f, ~0, QueryTriggerInteraction.Collide);
                Array.Sort(hits, (a, b2) => a.distance.CompareTo(b2.distance));
                AccionQuirurgica hallada = null;
                float dist = -1f;
                foreach (var h in hits)
                {
                    var a = h.collider.GetComponentInParent<AccionQuirurgica>();
                    if (a) { hallada = a; dist = h.distance; break; }
                }
                bool ok = hallada != null && hallada.tipo == tipos[i];
                sb.AppendLine((ok ? "PASS " : "FAIL ") + nombres[i] + " apuntable desde el jugador"
                    + " | distancia=" + dist.ToString("F2") + " m"
                    + " | el rayo da en=" + (hallada ? hallada.tipo : "nada"));
            }
        }
        catch (Exception e)
        {
            sb.AppendLine("FAIL excepcion " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        Finalizar(sb);
    }

    static void Finalizar(StringBuilder sb)
    {
        string ruta = Path.Combine(Environment.CurrentDirectory, "salida_mesa_cuello.txt");
        File.WriteAllText(ruta, sb.ToString());
        Debug.Log("[MesaCuelloN5] -> " + ruta);
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }

    // Límites calculados desde las mallas: Renderer.bounds llega desactualizado
    // justo después de cambiar la escala, y esto mide lo que de verdad se ve.
    static Bounds BoundsDe(Transform t)
    {
        bool hay = false;
        Bounds b = new Bounds();
        foreach (var mf in t.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh == null) continue;
            Bounds lb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 c = lb.center + Vector3.Scale(lb.extents,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                Vector3 w = mf.transform.TransformPoint(c);
                if (!hay) { b = new Bounds(w, Vector3.zero); hay = true; } else b.Encapsulate(w);
            }
        }
        if (!hay)
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            foreach (var r in rs)
            {
                if (!r.enabled) continue;
                if (!hay) { b = r.bounds; hay = true; } else b.Encapsulate(r.bounds);
            }
        }
        if (!hay) b = new Bounds(t.position, Vector3.zero);
        return b;
    }

    static bool Solapan(Bounds a, Bounds b)
    {
        return a.min.x < b.max.x && a.max.x > b.min.x
            && a.min.y < b.max.y && a.max.y > b.min.y
            && a.min.z < b.max.z && a.max.z > b.min.z;
    }

    static string Fmt(Vector3 v) => "(" + v.x.ToString("F3") + ", " + v.y.ToString("F3") + ", " + v.z.ToString("F3") + ")";

    static object Get(object o, string campo)
    {
        var f = typeof(ControlNivelVR).GetField(campo, F);
        return f == null ? null : f.GetValue(o);
    }
}
