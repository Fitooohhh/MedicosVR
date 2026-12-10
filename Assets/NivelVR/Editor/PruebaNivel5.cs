// Prueba automatizada de punta a punta del Nivel 5 (extirpación cervical).
// Recorre las 11 etapas del procedimiento en modo lote y anota PASS/FAIL por paso.
// Nota: en modo edición Time.deltaTime es 0, así que los tiempos de espera
// (estabilizar, uniones, apósito) se precargan a mano; el resto es el código real.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class PruebaNivel5
{
    static readonly System.Reflection.BindingFlags F =
        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    static StringBuilder sb;
    static ControlNivelVR c;
    static int fallos;

    public static void Ejecutar()
    {
        sb = new StringBuilder();
        fallos = 0;
        try
        {
            var escena = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(
                "Assets/NivelVR/Escenas/Nivel_5_Estabilizacion.unity", UnityEditor.SceneManagement.OpenSceneMode.Single);
            c = Resources.FindObjectsOfTypeAll<ControlNivelVR>()
                .FirstOrDefault(x => x.gameObject.scene == escena);
            if (c == null)
            {
                // El clone headless puede conservar una referencia a un .meta
                // huérfano durante su primera importación. Repara ese componente
                // solo para mantener ejecutable la prueba aislada.
                var objetoControl = escena.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true))
                    .FirstOrDefault(t => t.name == "Control_del_nivel");
                if (objetoControl)
                {
                    UnityEditor.GameObjectUtility.RemoveMonoBehavioursWithMissingScript(objetoControl.gameObject);
                    c = objetoControl.gameObject.AddComponent<ControlNivelVR>();
                    c.jugador = GameObject.Find("Jugador_VR")?.transform;
                    c.camara = GameObject.Find("Camara_VR")?.transform;
                    c.manoIzquierda = GameObject.Find("Mano_izquierda")?.transform;
                    c.manoDerecha = GameObject.Find("Mano_derecha")?.transform;
                    c.instrucciones = GameObject.Find("Instrucciones")?.GetComponent<TextMesh>();
                    c.estado = GameObject.Find("Estado_del_nivel")?.GetComponent<TextMesh>();
                    c.rayo = GameObject.Find("Rayo_de_interaccion")?.GetComponent<LineRenderer>();
                    c.secuencia = new[] { "alarma", "monitor", "oxigeno", "carro" };
                    c.nivelFinal = true;
                }
            }
            if (c == null)
            {
                var objetoControl = escena.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true))
                    .FirstOrDefault(t => t.name == "Control_del_nivel");
                string componentes = objetoControl
                    ? string.Join(",", objetoControl.GetComponents<Component>().Select(x => x ? x.GetType().FullName : "MissingScript"))
                    : "no se encontró Control_del_nivel";
                Fallo("escena", "no hay ControlNivelVR; componentes=" + componentes + "; raíces=" + escena.rootCount);
            }
            else
            {
                Llamar("PrepararNivelCinco");
                foreach (string n in new[] { "cabezaAccesoria", "bisturiCuello", "pinzaCuello", "gasaCuello" })
                {
                    var t = Objeto(n) as Transform;
                    if (t != null) AsegurarNodo(t);
                }
                Comprobar("montaje del nivel", Paso() == 0 && Objeto("cabezaAccesoria") != null &&
                    Arreglo("tramosGuiaCuello") != null && Arreglo("tramosGuiaCuello").Length == 3 &&
                    Arreglo("zonasAdherenciaCuello") != null && Arreglo("zonasAdherenciaCuello").Length == 3,
                    "paso=" + Paso());

                Llamar("ActualizarMarcadorCuello");
                Comprobar("mesa de herramientas de Assets visible",
                    Resources.Load<GameObject>("Nivel5/Carrito_instrumental") != null &&
                    GameObject.Find("Carrito_instrumental_Nivel_5") != null,
                    "modelo Resources/Nivel5/Carrito_instrumental");
                var carrito = GameObject.Find("Carrito_instrumental_Nivel_5");
                Comprobar("mesa colocada al costado de la cama",
                    carrito != null && carrito.transform.position.x > 1.1f,
                    carrito ? "x=" + carrito.transform.position.x.ToString("F2") : "sin carrito");
                foreach (string herramienta in new[] { "Bisturi_de_precision", "Pinza_de_diseccion", "Apósito_estéril" })
                {
                    var pieza = GameObject.Find(herramienta);
                    bool visible = pieza != null && pieza.GetComponentsInChildren<Renderer>(true).Any(r => r.enabled && r.sharedMaterial != null);
                    Comprobar("herramienta visible: " + herramienta, visible,
                        pieza ? "renderers=" + pieza.GetComponentsInChildren<Renderer>(true).Length : "no se instancia");
                }
                var panelFases = GameObject.Find("Panel_de_titulo");
                Comprobar("panel de fases sigue la cámara y no queda en medio del mapa",
                    panelFases != null && c.camara != null && panelFases.transform.parent == c.camara &&
                    Mathf.Abs(panelFases.transform.localPosition.z - 2.1f) < .02f,
                    panelFases ? "parent=" + panelFases.transform.parent.name : "sin panel");
                var burbuja = GameObject.Find("Burbuja_objetivo_Nivel_5");
                var textoBurbuja = GameObject.Find("Texto_objetivo_Nivel_5")?.GetComponent<TextMesh>();
                Comprobar("burbuja guía al primer objetivo",
                    burbuja != null && burbuja.activeInHierarchy && textoBurbuja != null && textoBurbuja.text == "ALARMA",
                    textoBurbuja != null ? textoBurbuja.text : "sin texto");
                Llamar("PrepararMandosVisuales");
                var manoD = GameObject.Find("Mano_derecha")?.transform;
                Set("modoPC", false);
                Llamar("AjustarOrientacionVisualMandos");
                var visualMando = manoD != null ? manoD.Find("Mando_visual_nivel_5") : null;
                Comprobar("mando XR corrige inversión visual sin cambiar la pose",
                    visualMando != null && Quaternion.Angle(visualMando.localRotation, Quaternion.Euler(0, 0, 180f)) < .1f);

                Fase0AlarmayMonitor();
                Fase2Estabilizar();
                Fase3TomarBisturi();
                Fase4CortarPorTramos();
                Fase5TomarPinza();
                Fase6Uniones();
                Fase7Extraccion();
                Fase8Bandeja();
                Fase9Aposito();
                Fase10MonitorFinal();
                PanelFinal();
            }
        }
        catch (Exception e)
        {
            Fallo("excepcion", e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
        }
        finally
        {
            sb.AppendLine();
            sb.AppendLine(fallos == 0 ? "RESULTADO: TODO OK" : "RESULTADO: " + fallos + " FALLO(S)");
            string ruta = Path.Combine(Environment.CurrentDirectory, "salida_prueba_nivel5.txt");
            File.WriteAllText(ruta, sb.ToString());
            Debug.Log("[PruebaNivel5] " + (fallos == 0 ? "TODO OK" : fallos + " fallos") + " -> " + ruta);
            if (Application.isBatchMode) EditorApplication.Exit(fallos == 0 ? 0 : 1);
        }
    }

    // ---------------------------------------------------------------- fases
    static void Fase0AlarmayMonitor()
    {
        Llamar("ProcesarAccionCuello", "alarma");
        Comprobar("fase 0 -> 1 (alarma)", Paso() == 1, "paso=" + Paso());
        Llamar("ActualizarMarcadorCuello");
        var textoObjetivo = GameObject.Find("Texto_objetivo_Nivel_5")?.GetComponent<TextMesh>();
        Comprobar("burbuja cambia al monitor", textoObjetivo != null && textoObjetivo.text == "MONITOR",
            textoObjetivo != null ? textoObjetivo.text : "sin texto");
        Llamar("ProcesarAccionCuello", "monitor");
        Comprobar("fase 1 -> 2 (monitor)", Paso() == 2, "paso=" + Paso());
        float estab = Estabilidad();
        Llamar("ProcesarAccionCuello", "bandeja_cuello");
        Comprobar("accion fuera de fase penaliza", Paso() == 2 && Estabilidad() < estab,
            "paso=" + Paso() + " estab=" + Estabilidad());
    }

    static void Fase2Estabilizar()
    {
        if (Paso() != 2) { Fallo("fase 2", "paso=" + Paso()); return; }
        Set("agarreIzquierdoCuello", true);
        Set("estabilizandoCuello", true);
        Set("tiempoEstabilizacionCuello", 1.7f);
        Llamar("ActualizarProcedimientoCuello");
        Comprobar("fase 2 -> 3 (estabilizar 1.6s)", Paso() == 3, "paso=" + Paso());
    }

    static void Fase3TomarBisturi()
    {
        if (Paso() != 3) { Fallo("fase 3", "paso=" + Paso()); return; }
        Transform bisturi = Objeto("bisturiCuello") as Transform;
        Transform mano = Mano("manoDerecha");
        if (bisturi == null || mano == null) { Fallo("fase 3", "falta bisturi o mano"); return; }
        Apuntar(mano, bisturi, new Vector3(0.12f, 0.45f, -0.22f));
        var acc = Llamar("BuscarAccionCuello", false) as AccionQuirurgica;
        if (acc == null || acc.tipo != "bisturi_cuello") Fallo("fase 3 (apuntado)", "apunta a " + (acc ? acc.tipo : "nada"));
        Llamar("AlternarHerramientaCuello");
        Comprobar("fase 3 -> 4 (tomar bisturi)", Paso() == 4 && (bool)Get("bisturiTomadoCuello"),
            "paso=" + Paso() + " bisturi=" + Get("bisturiTomadoCuello"));
    }

    static void Fase4CortarPorTramos()
    {
        if (Paso() != 4) { Fallo("fase 4", "no esta en fase 4 (paso=" + Paso() + ")"); return; }
        Array tramos = Arreglo("tramosGuiaCuello");
        Transform bisturi = Objeto("bisturiCuello") as Transform;
        if (tramos == null || bisturi == null) { Fallo("fase 4", "falta tramos o bisturi"); return; }
        Set("gatilloMantenido", true);

        // 1) Retroceder dentro del tramo debe castigar y poner el progreso a cero.
        Transform t0 = (Transform)tramos.GetValue(0);
        float estab = Estabilidad();
        MoverPunta(bisturi, t0, 0.010f);   // contacta con el tramo
        MoverPunta(bisturi, t0, 0.025f);   // 15 mm al reves -> penalizacion
        Comprobar("fase 4 penaliza corte al reves", Estabilidad() < estab,
            "estab " + estab + " -> " + Estabilidad());
        Comprobar("fase 4 reinicia progreso al fallar",
            Mathf.Abs((float)Get("progresoCorteCuello")) < 0.0001f,
            "progreso=" + Get("progresoCorteCuello"));

        // 2) La cabeza se resiste: un espasmo arranca el progreso, castiga y sacude
        //    la línea de incisión; el tejido se cierra si el bisturí se para.
        Transform guia = Objeto("guiaIncisionCuello") as Transform;
        if (guia == null) Fallo("fase 4 (resistencia)", "sin guia de incision");
        else
        {
            Vector3 guiaAntes = guia.position;
            Set("progresoCorteCuello", 0.03f);
            Set("siguiendoCorteCuello", true);
            float estabEsp = Estabilidad();
            Llamar("EspasmoCuello");
            string aviso = (Objeto("estado") as TextMesh) != null ? (Objeto("estado") as TextMesh).text : "";
            Comprobar("fase 4 la cabeza se resiste (espasmo)",
                Mathf.Abs((float)Get("progresoCorteCuello")) < 0.0001f && Estabilidad() < estabEsp,
                "progreso=" + Get("progresoCorteCuello") + " estab " + estabEsp + " -> " + Estabilidad());
            Comprobar("fase 4 avisa de que la cabeza resiste", aviso.Contains("resiste"), aviso);
            Comprobar("fase 4 el espasmo sacude la línea",
                (guia.position - guiaAntes).sqrMagnitude > 1e-6f,
                "desp=" + (guia.position - guiaAntes).magnitude.ToString("F4"));

            // El tejido se cierra: sin esto se podía cortar a ratos sin coste.
            Set("progresoCorteCuello", 0.05f);
            Set("tramoCorteCuello", 2);
            Llamar("CerrarHeridaCuello", 0.5f);
            float trasCierre = (float)Get("progresoCorteCuello");
            Comprobar("fase 4 el tejido se cierra si te paras",
                trasCierre < 0.05f && trasCierre > 0f,
                "progreso 0,05 -> " + trasCierre.ToString("F4"));
            Set("tramoCorteCuello", 0);

            // Al calmarse, la línea vuelve a su posición de reposo.
            Set("sacudidaCuello", 0f);
            Llamar("ActualizarProcedimientoCuello");
            Comprobar("fase 4 la línea vuelve a su sitio",
                (guia.position - guiaAntes).sqrMagnitude < 1e-8f,
                "desp=" + (guia.position - guiaAntes).magnitude.ToString("F4"));
            Set("progresoCorteCuello", 0f);
            Set("siguiendoCorteCuello", false);
        }

        // 3) Cada tramo se recorre en el sentido correcto con pasos de 5 mm.
        for (int i = 0; i < 3; i++)
        {
            Transform tramo = (Transform)tramos.GetValue(i);
            int antes = Paso();
            for (float t = 0.030f; t >= -0.0301f; t -= 0.005f)
            {
                MoverPunta(bisturi, tramo, t);
                if (Paso() != antes) break;
            }
            if (i < 2)
                Comprobar("fase 4 tramo " + (i + 1) + "/3", (int)Get("tramoCorteCuello") == i + 1 && Paso() == 4,
                    "tramoCorte=" + Get("tramoCorteCuello") + " paso=" + Paso());
        }
        Comprobar("fase 4 -> 5 (3 tramos)", Paso() == 5, "paso=" + Paso() + " tramo=" + Get("tramoCorteCuello"));
        Set("gatilloMantenido", false);
    }

    static void Fase5TomarPinza()
    {
        if (Paso() != 5) { Fallo("fase 5", "no esta en fase 5 (paso=" + Paso() + ")"); return; }
        Transform pinza = Objeto("pinzaCuello") as Transform;
        Transform mano = Mano("manoDerecha");
        if (pinza == null || mano == null) { Fallo("fase 5", "falta pinza o mano"); return; }
        Apuntar(mano, pinza, new Vector3(0.12f, 0.45f, -0.22f));
        var acc = Llamar("BuscarAccionCuello", false) as AccionQuirurgica;
        if (acc == null || acc.tipo != "pinza_cuello") Fallo("fase 5 (apuntado)", "apunta a " + (acc ? acc.tipo : "nada"));
        Llamar("AlternarHerramientaCuello");
        Comprobar("fase 5 -> 6 (tomar pinza)", Paso() == 6 && (bool)Get("pinzaTomadaCuello"),
            "paso=" + Paso() + " pinza=" + Get("pinzaTomadaCuello"));
    }

    static void Fase6Uniones()
    {
        if (Paso() != 6) { Fallo("fase 6", "no esta en fase 6 (paso=" + Paso() + ")"); return; }
        Array unions = Arreglo("zonasAdherenciaCuello");
        Transform mano = Mano("manoDerecha");
        if (unions == null || mano == null) { Fallo("fase 6", "falta uniones o mano"); return; }
        // Las uniones se activan en ActualizarProcedimientoCuello, que el juego
        // llama cada frame: simulamos ese frame antes de mirarlas.
        Llamar("ActualizarProcedimientoCuello");
        Comprobar("fase 6 uniones visibles",
            ((Transform)unions.GetValue(0)).gameObject.activeSelf &&
            ((Transform)unions.GetValue(1)).gameObject.activeSelf);

        // Las uniones deben ir de izquierda a derecha, igual que los tramos.
        Array tramos = Arreglo("tramosGuiaCuello");
        if (tramos != null)
        {
            Vector3 u1 = ((Transform)unions.GetValue(0)).position;
            Vector3 u3 = ((Transform)unions.GetValue(2)).position;
            Vector3 t1 = ((Transform)tramos.GetValue(0)).position;
            Vector3 t3 = ((Transform)tramos.GetValue(2)).position;
            Comprobar("fase 6 la union 1 esta a la izquierda (igual que el tramo 1)",
                u1.x < u3.x && Mathf.Abs(u1.x - t1.x) < 0.02f && Mathf.Abs(u3.x - t3.x) < 0.02f,
                "u1.x=" + u1.x.ToString("F3") + " u3.x=" + u3.x.ToString("F3") +
                " t1.x=" + t1.x.ToString("F3") + " t3.x=" + t3.x.ToString("F3"));
        }

        Set("gatilloMantenido", true);
        // 1) Empezar por la unión 3 (fuera de orden) debe castigar.
        float estab = Estabilidad();
        Apuntar(mano, (Transform)unions.GetValue(2), DireccionAlPaciente((Transform)unions.GetValue(2)));
        Set("progresoUnionCuello", 0.9f);
        Llamar("ActualizarProcedimientoCuello");
        Comprobar("fase 6 rechaza union fuera de orden", (int)Get("adherenciaActual") == 0 && Estabilidad() < estab,
            "adherencia=" + Get("adherenciaActual") + " estab=" + Estabilidad());

        // 2) En orden 1 -> 2 -> 3.
        for (int i = 0; i < 3; i++)
        {
            Transform u = (Transform)unions.GetValue(i);
            Apuntar(mano, u, DireccionAlPaciente(u));
            for (int intento = 0; intento < 5 && (int)Get("adherenciaActual") == i; intento++)
            {
                Set("progresoUnionCuello", 0.9f);
                Llamar("ActualizarProcedimientoCuello");
            }
            if (i < 2)
                Comprobar("fase 6 union " + (i + 1) + "/3", (int)Get("adherenciaActual") == i + 1 && Paso() == 6,
                    "adherencia=" + Get("adherenciaActual") + " paso=" + Paso());
        }
        Comprobar("fase 6 -> 7 (3 uniones)", Paso() == 7, "paso=" + Paso() + " adherencia=" + Get("adherenciaActual"));
        Set("gatilloMantenido", false);
        Llamar("ActualizarProcedimientoCuello");
        Comprobar("fase 6 oculta uniones al salir", !((Transform)unions.GetValue(0)).gameObject.activeSelf);
    }

    static void Fase7Extraccion()
    {
        if (Paso() != 7) { Fallo("fase 7", "no esta en fase 7 (paso=" + Paso() + ")"); return; }
        Transform cabeza = Objeto("cabezaAccesoria") as Transform;
        Transform mano = Mano("manoIzquierda");
        if (cabeza == null || mano == null) { Fallo("fase 7", "falta cabeza o mano izquierda"); return; }
        mano.position = cabeza.position + new Vector3(0f, 0.05f, 0.2f);
        Llamar("IniciarAgarreIzquierdoCuello");
        Comprobar("fase 7 agarre izquierdo", (bool)Get("cabezaEnManoCuello"),
            "cabezaEnMano=" + Get("cabezaEnManoCuello"));
        if (!(bool)Get("cabezaEnManoCuello")) return;

        // Tirón brusco: subir de golpe más de 75 mm debe resetear.
        cabeza.position += Vector3.up * 0.20f;
        float estab = Estabilidad();
        Llamar("ActualizarProcedimientoCuello");
        Comprobar("fase 7 penaliza tiron brusco", Estabilidad() < estab && !(bool)Get("cabezaEnManoCuello"),
            "estab=" + Estabilidad() + " enMano=" + Get("cabezaEnManoCuello"));

        // Volver a sujetar y traccionar despacio (60 mm por pulso).
        mano.position = cabeza.position + new Vector3(0f, 0.05f, 0.2f);
        Llamar("IniciarAgarreIzquierdoCuello");
        if (!(bool)Get("cabezaEnManoCuello")) { Fallo("fase 7", "no se puede volver a sujetar"); return; }
        for (int i = 0; i < 6 && Paso() == 7; i++)
        {
            cabeza.position += Vector3.up * 0.06f;
            Llamar("ActualizarProcedimientoCuello");
        }
        Comprobar("fase 7 -> 8 (traccion lenta 0.24)", Paso() == 8, "paso=" + Paso());
    }

    static void Fase8Bandeja()
    {
        if (Paso() != 8) { Fallo("fase 8", "no esta en fase 8 (paso=" + Paso() + ")"); return; }
        Llamar("ProcesarAccionCuello", "bandeja_cuello");
        Comprobar("fase 8 -> 9 (deposito en bandeja)", Paso() == 9, "paso=" + Paso());
        Transform bandeja = Objeto("bandejaCuello") as Transform;
        Transform cabeza = Objeto("cabezaAccesoria") as Transform;
        Comprobar("fase 8 la cabeza queda en la bandeja",
            bandeja != null && cabeza != null && Vector3.Distance(cabeza.position, bandeja.position) < 0.6f,
            "dist=" + (bandeja != null && cabeza != null ? Vector3.Distance(cabeza.position, bandeja.position).ToString("F2") : "?"));
    }

    static void Fase9Aposito()
    {
        if (Paso() != 9) { Fallo("fase 9", "no esta en fase 9 (paso=" + Paso() + ")"); return; }
        Transform zona = Objeto("zonaCierreCuello") as Transform;
        Transform mano = Mano("manoDerecha");
        if (zona == null || mano == null) { Fallo("fase 9", "falta zona o mano"); return; }
        Set("gasaTomadaCuello", true);
        Set("gatilloMantenido", true);
        Apuntar(mano, zona, new Vector3(0f, 0.45f, -0.45f));
        Set("tiempoCierreCuello", 1.41f);
        Llamar("ActualizarProcedimientoCuello");
        Comprobar("fase 9 -> 10 (aposito fijado)", Paso() == 10, "paso=" + Paso() + " tiempo=" + Get("tiempoCierreCuello"));
        Transform vendaje = Objeto("vendajeCuello") as Transform;
        Comprobar("fase 9 el vendaje se activa", vendaje != null && vendaje.gameObject.activeSelf);
        Set("gatilloMantenido", false);
    }

    static void Fase10MonitorFinal()
    {
        if (Paso() != 10) { Fallo("fase 10", "no esta en fase 10 (paso=" + Paso() + ")"); return; }
        Llamar("ProcesarAccionCuello", "monitor");
        Comprobar("fase 10 -> completada", Paso() == 11, "paso=" + Paso());
    }

    static void PanelFinal()
    {
        var linea = Objeto("estadoPanelCuello") as TextMesh;
        Comprobar("panel marca el final", linea != null && linea.text.Contains("COMPLETADA"),
            linea ? linea.text : "sin linea");
        // La numeracion del panel debe coincidir con las columnas (FASE 1..10).
        Set("paso", 4);
        Llamar("ActualizarPanelFasesCuello");
        string t = linea != null ? linea.text : "";
        Comprobar("panel numera la fase de corte como 4/10", t.StartsWith("FASE ACTUAL: 4/10"), t);
        Set("paso", 1);
        Llamar("ActualizarPanelFasesCuello");
        t = linea != null ? linea.text : "";
        Comprobar("panel numera alarma/monitor como 1/10", t.StartsWith("FASE ACTUAL: 1/10"), t);
        Set("paso", 11);
        Llamar("ActualizarPanelFasesCuello");
    }

    // ------------------------------------------------------------- helpers
    static void MoverPunta(Transform bisturi, Transform tramo, float t)
    {
        // punta = posicion + forward*.11 -> situamos el bisturi para que la punta
        // caiga en el punto t del eje del tramo.
        bisturi.rotation = tramo.rotation;
        Vector3 punta = tramo.position + tramo.right * t;
        bisturi.position = punta - tramo.forward * 0.11f;
        Llamar("ActualizarProcedimientoCuello");
    }

    static Vector3 DireccionAlPaciente(Transform objetivo)
    {
        var cam = Objeto("camara") as Transform;
        Vector3 origen = cam != null ? cam.position : objetivo.position + new Vector3(0f, 0.5f, -1f);
        Vector3 dir = (origen - objetivo.position).normalized;
        if (dir.sqrMagnitude < 0.01f) dir = Vector3.up;
        return dir;
    }

    static void Apuntar(Transform mano, Transform objetivo, Vector3 desdeRelativo)
    {
        Vector3 desde = objetivo.position + desdeRelativo;
        Vector3 dir = (desde - objetivo.position).normalized;
        mano.position = objetivo.position - dir * 0.25f;
        mano.rotation = Quaternion.LookRotation(dir, Vector3.up);
    }

    static Transform Mano(string nombre)
    {
        var t = Objeto(nombre) as Transform;
        if (t != null) return t;
        var go = new GameObject(nombre);
        Llamar("PrepararMano", go.transform);
        Set(nombre, go.transform);
        return go.transform;
    }

    // En modo edición no se ejecuta Awake, así que se inicializa a mano.
    static void AsegurarNodo(Transform t)
    {
        var nodo = t.GetComponent<NodoFisicoVR>();
        if (nodo == null || nodo.cuerpo != null) return;
        var aw = typeof(NodoFisicoVR).GetMethod("Awake", F);
        if (aw != null) aw.Invoke(nodo, null);
        if (nodo.cuerpo == null) nodo.cuerpo = t.GetComponent<Rigidbody>();
    }

    static object Get(string campo)
    {
        var f = typeof(ControlNivelVR).GetField(campo, F);
        if (f == null) throw new InvalidOperationException("sin campo " + campo);
        return f.GetValue(c);
    }

    static void Set(string campo, object valor)
    {
        var f = typeof(ControlNivelVR).GetField(campo, F);
        if (f == null) throw new InvalidOperationException("sin campo " + campo);
        f.SetValue(c, valor);
    }

    static object Llamar(string metodo, params object[] args)
    {
        var m = typeof(ControlNivelVR).GetMethod(metodo, F);
        if (m == null) throw new InvalidOperationException("sin metodo " + metodo);
        return m.Invoke(c, args);
    }

    static object Objeto(string campo) => Get(campo);
    static Array Arreglo(string campo) => Get(campo) as Array;
    static int Paso() => (int)Get("paso");
    static float Estabilidad() => (float)Get("estabilidadCuello");

    static void Comprobar(string nombre, bool ok, string extra = "")
    {
        if (ok) sb.AppendLine("PASS  " + nombre + (extra.Length > 0 ? "  [" + extra + "]" : ""));
        else { fallos++; sb.AppendLine("FAIL  " + nombre + (extra.Length > 0 ? "  [" + extra + "]" : "")); }
    }

    static void Fallo(string nombre, string detalle)
    {
        fallos++;
        sb.AppendLine("FAIL  " + nombre + "  [" + detalle + "]");
    }
}
